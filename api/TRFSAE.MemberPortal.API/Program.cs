using Supabase;
using Scalar.AspNetCore;
using TRFSAE.MemberPortal.API.Interfaces;
using TRFSAE.MemberPortal.API.Services;
using dotenv.net;
using System.Text.Json.Serialization;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);
{
    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<IRoleService, RoleService>();
    builder.Services.AddScoped<IProjectService, ProjectService>();
    builder.Services.AddScoped<IProjectColumnService, ProjectColumnService>();
    builder.Services.AddScoped<ITaskService, TaskService>();
    builder.Services.AddScoped<IOrderService, OrderService>();
    // builder.Services.AddScoped<IGoogleSheetsService, GoogleSheetsService>();
}

// register Supabase client as scoped for reuse across project
builder.Services.AddScoped(provider =>
{
    var options = new SupabaseOptions
    {
        AutoConnectRealtime = true,
        AutoRefreshToken = true,
    };

    var url = builder.Configuration["SupabaseUrl"] ?? throw new InvalidOperationException("Supabase URL is not configured.");
    var key = builder.Configuration["SupabaseKey"] ?? throw new InvalidOperationException("Supabase Key is not configured.");

    var client = new Client(url, key, options);

    // Synchronously initialize the client
    client.InitializeAsync().GetAwaiter().GetResult();

    return client;
});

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
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
// using (var scope = app.Services.CreateScope())
// {
//     var googleSheetsService = scope.ServiceProvider.GetRequiredService<IGoogleSheetsService>();

//     // Initialize Google Sheets API once
//     await googleSheetsService.ListenToSupabaseChangesAsync();
// }

app.Run();
