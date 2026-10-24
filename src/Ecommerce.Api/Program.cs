using System.Text;
using Ecommerce.Application.Catalog;
using Ecommerce.Bootstrapper;
using Ecommerce.Common;
using Ecommerce.Common.Interceptors;
using Ecommerce.Common.Middlewares;
using Ecommerce.Common.Utilities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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

// 4. Rate Limiting (OWASP A04: Unrestricted Resource Consumption)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Global 10 requests per second
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: "global",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromSeconds(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Per endpoint: 5 requests per second, partitioned by HTTP method and route.
    options.AddPolicy("perEndpoint", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"{context.Request.Method}:{context.Request.Path}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromSeconds(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// 5. OpenAPI & Scalar API Documentation
builder.Services.AddOpenApi();

var app = builder.Build();

// Dummy catalog data for local development and test runs only; never runs in Staging/Production.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<ICatalogSeeder>().SeedAsync();
}

// Security, STRIDE telemetry, and exception middleware.
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ThreatMitigationMiddleware>();
app.UseMiddleware<ExceptionHandler>();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapOpenApi();
app.MapScalarApiReference();

app.Run();

public partial class Program { }
