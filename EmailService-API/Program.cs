using EmailService_API.Models;
using Microsoft.EntityFrameworkCore;
using EmailService_API.Services;
using EmailService_API.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace EmailService_API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Logging.AddSimpleConsole(options =>
            {
                options.TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z' ";
                options.SingleLine = true;
                options.ColorBehavior = Microsoft.Extensions.Logging.Console.LoggerColorBehavior.Enabled;
            });

            // Add services to the container.
            var connectionString = builder.Configuration.GetConnectionString("EmailServiceContextConnection");
            builder.Services.AddDbContext<EmailServiceContext>(options =>
                options.UseNpgsql(connectionString));

            // Configure Data Protection to use database
            builder.Services.AddDataProtection()
                .SetApplicationName("EmailService-API")
                .PersistKeysToDbContext<EmailServiceContext>();

            builder.Services.AddControllers();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                // API Key authentication
                c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
                {
                    Description = "API Key authentication. Header: X-API-Key",
                    Name = "X-API-Key",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "ApiKeyScheme"
                });

                // JWT Bearer authentication
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });
                
                c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("ApiKey", document)] = new List<string>(),
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
                });
            });

            // JWT Authentication (for backward compatibility)
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? ""))
                };
            });

            // Register services
            builder.Services.AddScoped<IApiKeyService, ApiKeyService>();
            builder.Services.AddSingleton<ITokenService, TokenService>();
            builder.Services.Configure<SolaceOptions>(builder.Configuration.GetSection(SolaceOptions.SectionName));
            builder.Services.AddSingleton<SolaceMessagePublisher>();
            builder.Services.AddSingleton<ISolaceMessagePublisher>(
                serviceProvider => serviceProvider.GetRequiredService<SolaceMessagePublisher>());
            builder.Services.AddHostedService<SolaceMessagePublisher>(
                serviceProvider => serviceProvider.GetRequiredService<SolaceMessagePublisher>());

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // app.UseHttpsRedirection();

            // JWT Authentication (for backward compatibility - must run before API key middleware)
            app.UseAuthentication();

            // API Key authentication middleware (runs after JWT, sets up ClaimsPrincipal if no JWT)
            app.UseApiKeyAuthentication();
            
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
