using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Domain.Commons.Interceptors;
using WebApplication1.Domain.Commons.Middlewares;
using WebApplication1.Domain.Commons.Utilities;
using WebApplication1.Domain.Modules;
using WebApplication1.Infrastructure.Persistances;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

//Register Modules
builder.Services
    .AddUserModule();

//Response Wrapper
builder.Services.AddControllers(options => { options.Filters.Add<ApiResponseWrapper>(); });

//Validation Standardization
builder.Services.Configure<ApiBehaviorOptions>(options => { options.ConfigureStandardizedValidation(); });

//Database Connection
builder.Services.AddDbContext<DatabaseContext>(options => { options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")).UseSnakeCaseNamingConvention(); });

var app = builder.Build();

//app.UseHttpsRedirection();
app.UseMiddleware<ExceptionHandler>(); //Global Middleware for Exception Handling
app.UseAuthorization();
app.MapControllers();

app.Run();
