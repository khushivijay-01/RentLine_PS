using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.Sqlite;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;

namespace RentLine.Extensions;

public static class SwaggerHost
{
    public static void Run(AppPaths paths)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://localhost:5080");
        var secret = JwtSecret.Load(Path.GetDirectoryName(paths.DatabasePath) ?? AppContext.BaseDirectory);
        var accessor = new HttpContextAccessor();
        builder.Services.AddSingleton<IHttpContextAccessor>(accessor);
        var appServices = AppServices.Create(paths, new ApiCurrentUser(accessor));
        new DatabaseInitializer(appServices.Connections).CreateTables();
        builder.Services.AddSingleton(appServices.Auth);
        builder.Services.AddSingleton(appServices.Users);
        builder.Services.AddSingleton(appServices.Roles);
        builder.Services.AddSingleton(appServices.Invites);
        builder.Services.AddSingleton(appServices.Building);
        builder.Services.AddSingleton(appServices.BuildingStaff);
        builder.Services.AddSingleton(appServices.BuildingOverview);
        builder.Services.AddSingleton(appServices.Occupancy);
        builder.Services.AddSingleton(appServices.Ledger);
        builder.Services.AddSingleton(appServices.Complaints);
        builder.Services.AddSingleton(appServices.Repairs);
        builder.Services.AddSingleton(appServices.Gate);
        builder.Services.AddSingleton(appServices.Visitors);
        builder.Services.AddSingleton(appServices.EmailLog);
        builder.Services.AddSingleton(appServices.DueReminders);
        builder.Services.AddHostedService<DueReminderHostedService>();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidIssuer = JwtSecret.Issuer,
                    ValidAudience = JwtSecret.Audience,
                    ClockSkew = TimeSpan.Zero
                };
            });
        builder.Services.AddAuthorization();
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("RentLineWeb", policy =>
            {
                policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Description = "Enter Bearer and the JWT from login."
            });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });
        var app = builder.Build();
        app.Use(HandleDatabaseBusy);
        app.UseCors("RentLineWeb");
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseSwagger();
        app.UseSwaggerUI();
        app.MapControllers();
        Console.WriteLine("Swagger is running at http://localhost:5080/swagger");
        app.Run();
    }

    private static async Task HandleDatabaseBusy(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (SqliteException ex) when (IsBusyOrLocked(ex))
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new ApiMessage
            {
                Message = "The database is busy. Try the command again."
            });
        }
        catch (SqliteException)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new ApiMessage
            {
                Message = "The request could not be completed."
            });
        }
    }

    private static bool IsBusyOrLocked(SqliteException exception)
    {
        return exception.SqliteErrorCode is 5 or 6;
    }
}
