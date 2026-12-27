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

// Settings given when starting the API win over the file, so `bun dev:local` can't pick up the real database from it.
DotEnv.Load(new DotEnvOptions(overwriteExistingVars: false));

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
}

// Every table has row-level security on, so any key but the secret one silently reads and changes nothing.
var supabaseUrl = builder.Configuration["SupabaseUrl"] ?? throw new InvalidOperationException("Supabase URL is not configured.");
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

    var client = new Client(supabaseUrl, supabaseKey, options);

    // Synchronously initialize the client
    client.InitializeAsync().GetAwaiter().GetResult();

    // Off by default, and then every write with a role, status, priority or subsystem sends the C# enum's number,
    // which Postgres refuses. Uses the names in Enums.cs.
    client.Postgrest.Options.SerializeEnumsAsStrings = true;

    return client;
});

// Sign-in: every request needs a token from the portal's Supabase Auth (Google sign-in, with portal access).
// The token's signature is checked against Supabase's published keys, which needs asymmetric signing keys
// (Supabase Dashboard -> Project Settings -> JWT Keys).
{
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
        // A named policy replaces the fallback one, so it has to check portal access itself.
        .AddPolicy(PortalAccess.AdminPolicy, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(ctx => PortalAccess.Level(ctx.User) is not null)
            .RequireAssertion(async ctx => ctx.Resource is HttpContext http
                && await PortalAccess.MemberAsync(ctx.User, http.RequestServices.GetRequiredService<IUserService>()) is { } me
                && Permissions.IsAdmin(me)));
}

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter());
    });

// Member, project, and order lists are repetitive JSON, so they shrink a lot.
builder.Services.AddResponseCompression();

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

app.UseResponseCompression();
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
// A saved change to the team's work counts as contributing. Changes to member records don't: updating your own shirt
// size isn't work on the car. A failure here is only logged, since the change itself has already saved.
app.Use(async (context, next) =>
{
    await next();
    string[] work = ["/api/projects", "/api/orders", "/api/season"];
    if (HttpMethods.IsGet(context.Request.Method) || context.Response.StatusCode is < 200 or > 299
        || !work.Any(path => context.Request.Path.StartsWithSegments(path))) return;
    try
    {
        var users = context.RequestServices.GetRequiredService<IUserService>();
        if (await PortalAccess.MemberIdAsync(context.User, users) is { } id) await users.ContributedAsync(id);
    }
    catch (Exception e)
    {
        app.Logger.LogError(e, "Couldn't record a contribution");
    }
});
app.MapControllers();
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

/// <summary>
/// Sends times in UTC whatever the server's time zone. Deadlines are midnight UTC and the client keeps only the day,
/// so in Louisiana's time zone Jan 2 would go out as Jan 1, 6 PM and show a day early.
/// </summary>
sealed class UtcDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => reader.GetDateTime();
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value);
}
