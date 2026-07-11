using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Application.Models.Requests;
using WebApplication1.Domain.Commons.Interceptors;
using WebApplication1.Domain.Commons.Middlewares;
using WebApplication1.Domain.Commons.Utilities;
using WebApplication1.Domain.Entities.User;
using WebApplication1.Domain.Modules;
using WebApplication1.Infrastructure;
using WebApplication1.Infrastructure.Persistances;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

//Register Modules
builder.Services
    .AddAppModule() // infrasctucture module
    .AddAuthModule();

//Response Wrapper
builder.Services.AddControllers(options => { options.Filters.Add<ApiResponseWrapper>(); });

//Validation Standardization
builder.Services.Configure<ApiBehaviorOptions>(options => { options.ConfigureStandardizedValidation(); });

//Database Connection
builder.Services.AddDbContext<DatabaseContext>(options => { options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")).UseSnakeCaseNamingConvention(); });

//AutoMapper
builder.Services.AddAutoMapper(cfg =>
    {
        cfg.CreateMap<RegisterRequest, Users>()
            .ForMember(
                dest => dest.Password,
                opt => opt.Ignore()
            );
    }
);

var app = builder.Build();

//app.UseHttpsRedirection();
app.UseMiddleware<ExceptionHandler>(); //Global Middleware for Exception Handling
app.UseAuthorization();
app.MapControllers();

app.Run();
