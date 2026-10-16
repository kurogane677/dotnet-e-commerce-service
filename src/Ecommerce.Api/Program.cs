using System.Text;
using Ecommerce.Application;
using Ecommerce.Common;
using Ecommerce.Common.Interceptors;
using Ecommerce.Common.Middlewares;
using Ecommerce.Common.Utilities;
using Ecommerce.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Modular Library Registrations
builder.Services
    .AddCommonModule()
    .AddApplicationModule()
    .AddPersistenceModule(builder.Configuration);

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
var jwtKey = builder.Configuration["Jwt:key"] ?? "$#@!INISECRETKEYRAHASIAABACOTBATKUDUPANJANGANJING123454321!@#";
var jwtIssuer = builder.Configuration["Jwt:issuer"] ?? "Local";
var jwtAudience = builder.Configuration["Jwt:audience"] ?? "Local";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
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

// Global Exception Handler Middleware
app.UseMiddleware<ExceptionHandler>();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapOpenApi();
app.MapScalarApiReference();

app.Run();

public partial class Program { }
