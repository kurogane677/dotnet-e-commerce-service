using System.Text;
using Ecommerce.Bootstrapper;
using Ecommerce.Common;
using Ecommerce.Common.Interceptors;
using Ecommerce.Common.Middlewares;
using Ecommerce.Common.Utilities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddCommonModule()
    .AddEcommerceModules(builder.Configuration);

// 2. Response Wrapper & Validation Standardization
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ApiResponseWrapper>();
});

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.ConfigureStandardizedValidation();
});

// 3. JWT Authentication & Authorization
var jwtKey = builder.Configuration["Jwt:key"]
    ?? (builder.Environment.IsDevelopment() ? throw new InvalidOperationException("Jwt:key must be configured through user secrets or environment variables") : throw new InvalidOperationException("Jwt:key is required"));
var jwtIssuer = builder.Configuration["Jwt:issuer"] ?? "Local";
var jwtAudience = builder.Configuration["Jwt:audience"] ?? "Local";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new Ecommerce.Common.Responses.BaseResponse<object?> { success = false, message = "Unauthorized", traceId = System.Diagnostics.Activity.Current?.Id ?? context.HttpContext.TraceIdentifier });
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new Ecommerce.Common.Responses.BaseResponse<object?> { success = false, message = "Forbidden", traceId = System.Diagnostics.Activity.Current?.Id ?? context.HttpContext.TraceIdentifier });
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("ADMIN"));
    options.AddPolicy("SellerOrAdmin", policy => policy.RequireRole("SELLER", "ADMIN"));
    options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());
});

// 4. OpenAPI & Scalar API Documentation
builder.Services.AddOpenApi();

var app = builder.Build();

// CLI database migration & seeding support (e.g. dotnet run -- --migrate --seed)
var hasMigrate = args.Contains("--migrate");
var hasSeed = args.Contains("--seed");
var hasSeedClear = args.Contains("--seed-clear");

if (hasMigrate || hasSeed || hasSeedClear)
{
    using var scope = app.Services.CreateScope();

    if (hasMigrate)
    {
        Console.WriteLine("[Database] Applying pending EF Core migrations...");
        var migrator = scope.ServiceProvider.GetRequiredService<Ecommerce.Application.Common.IDatabaseMigrator>();
        await migrator.MigrateAsync();
        Console.WriteLine("[Database] Migrations applied successfully.");
    }

    if (hasSeed || hasSeedClear)
    {
        Console.WriteLine("[CatalogSeeder] Seeding catalog data with Bogus...");
        var seeder = scope.ServiceProvider.GetRequiredService<Ecommerce.Application.Catalog.ICatalogSeeder>();
        var res = await seeder.SeedAsync(clearExisting: hasSeedClear);
        Console.WriteLine($"[CatalogSeeder] Finished: {res.Message} (Categories: {res.CategoriesCount}, Products: {res.ProductsCount})");
    }

    return;
}

// Global Exception Handler Middleware
app.UseMiddleware<ExceptionHandler>();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapOpenApi();
app.MapScalarApiReference();

app.Run();

public partial class Program { }
