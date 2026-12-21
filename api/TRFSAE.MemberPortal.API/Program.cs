using Supabase;
using Scalar.AspNetCore;
using TRFSAE.MemberPortal.API;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Services;
using dotenv.net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Tokens;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);
{
    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<IProjectService, ProjectService>();
    builder.Services.AddScoped<IProjectColumnService, ProjectColumnService>();
    builder.Services.AddScoped<ITaskService, TaskService>();
    builder.Services.AddScoped<IOrderService, OrderService>();
    builder.Services.AddScoped<ISeasonService, SeasonService>();
    builder.Services.AddScoped<IAuditService, AuditService>();
    builder.Services.AddScoped<IRolloverService, RolloverService>();
    // builder.Services.AddScoped<IGoogleSheetsService, GoogleSheetsService>();
}

// Every table has row-level security on, so any key but the secret one silently reads and changes nothing.
var supabaseKey = builder.Configuration["SupabaseKey"] ?? throw new InvalidOperationException("Supabase Key is not configured.");
if (!supabaseKey.StartsWith("sb_secret_")
    && !(supabaseKey.Count(c => c == '.') == 2
        && new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(supabaseKey).TryGetPayloadValue<string>("role", out var keyRole)
        && keyRole == "service_role"))
    throw new InvalidOperationException("SupabaseKey must be the project's secret (service role) key, not the publishable one.");

// One Supabase client for the whole app. It holds no per-user state (it signs every request with the
// secret key), and building one per request opened a realtime socket on each call.
builder.Services.AddSingleton(provider =>
{
    var options = new SupabaseOptions
    {
        AutoConnectRealtime = false,
        AutoRefreshToken = false,
    };

    var url = builder.Configuration["SupabaseUrl"] ?? throw new InvalidOperationException("Supabase URL is not configured.");

    var client = new Client(url, supabaseKey, options);

    // Synchronously initialize the client
    client.InitializeAsync().GetAwaiter().GetResult();

    return client;
});

// Sign-in: every request needs a token from the portal's Supabase Auth (Google sign-in, with portal access).
// The token's signature is checked against Supabase's published keys, which needs asymmetric signing keys
// (Supabase Dashboard -> Project Settings -> JWT Keys).
{
    var supabaseUrl = builder.Configuration["SupabaseUrl"] ?? throw new InvalidOperationException("Supabase URL is not configured.");
    // ponytail: keys are cached and refetched every 12h; after a key rotation, restart or wait for the refresh.
    var keys = new ConfigurationManager<JsonWebKeySet>(
        $"{supabaseUrl}/auth/v1/.well-known/jwks.json",
        new JwksRetriever(),
        new HttpDocumentRetriever { RequireHttps = supabaseUrl.StartsWith("https://") });

    builder.Services.AddAuthentication("Bearer").AddJwtBearer("Bearer", options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = $"{supabaseUrl}/auth/v1",
            ValidAudience = "authenticated",
            IssuerSigningKeyResolver = (_, _, _, _) => keys.GetConfigurationAsync().GetAwaiter().GetResult().GetSigningKeys(),
        };
    });

    builder.Services.AddAuthorizationBuilder()
        .SetFallbackPolicy(new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(ctx => PortalAccess.Level(ctx.User) is not null)
            .Build())
        // Managing members (adding, removing, roles, dues) is for portal admins: the Admin and Superadmin roles.
        .AddPolicy(PortalAccess.AdminPolicy, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(async ctx => ctx.Resource is HttpContext http
                && await PortalAccess.MemberAsync(ctx.User, http.RequestServices.GetRequiredService<IUserService>()) is { } me
                && Permissions.IsAdmin(me)));
}

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// CORS stuff
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://127.0.0.1:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

app.UseCors("AllowReactApp");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

// app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
// using (var scope = app.Services.CreateScope())
// {
//     var googleSheetsService = scope.ServiceProvider.GetRequiredService<IGoogleSheetsService>();

//     // Initialize Google Sheets API once
//     await googleSheetsService.ListenToSupabaseChangesAsync();
// }

app.Run();

/// <summary>Reads who's calling from their sign-in token. Same rule as the portal's sign-in: a Google sign-in.</summary>
static class PortalAccess
{
    public const string AdminPolicy = "PortalAdmin";

    /// <summary>The caller's portal level, or null if they have no portal access. Any level lets them in; admin rights come from the role.</summary>
    public static string? Level(System.Security.Claims.ClaimsPrincipal user)
    {
        static JsonElement? Json(System.Security.Claims.ClaimsPrincipal user, string type) =>
            user.FindFirst(type)?.Value is { } value ? JsonDocument.Parse(value).RootElement : null;

        var isGoogle = Json(user, "app_metadata")?.TryGetProperty("provider", out var provider) == true && provider.GetString() == "google";
        return isGoogle && Json(user, "access")?.TryGetProperty("portal", out var level) == true ? level.GetString() : null;
    }

    /// <summary>The caller's sign-in email, lowercased.</summary>
    public static string? Email(System.Security.Claims.ClaimsPrincipal user) => user.FindFirst("email")?.Value.ToLowerInvariant();

    /// <summary>The caller's member record, or null if their sign-in email has no member record.</summary>
    public static async Task<TRFSAE.MemberPortal.API.DTOs.UserDetailDto?> MemberAsync(System.Security.Claims.ClaimsPrincipal user, IUserService users) =>
        Email(user) is { } email ? await users.GetUserByEmailAsync(email) : null;

    /// <summary>The caller's member record ID, or null if their sign-in email has no member record.</summary>
    public static async Task<Guid?> MemberIdAsync(System.Security.Claims.ClaimsPrincipal user, IUserService users) =>
        (await MemberAsync(user, users))?.Id;
}

sealed class JwksRetriever : IConfigurationRetriever<JsonWebKeySet>
{
    public async Task<JsonWebKeySet> GetConfigurationAsync(string address, IDocumentRetriever retriever, CancellationToken cancel) =>
        new(await retriever.GetDocumentAsync(address, cancel));
}
