
using DepiProject.Data;
using DepiProject.Model;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;
using DepiProject.Services;

namespace DepiProject
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Controllers
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler =
                        ReferenceHandler.IgnoreCycles;
                });

            builder.Services.AddEndpointsApiExplorer();

            // Database
            builder.Services.AddDbContext<DepiDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")
                )
            );

            // Swagger + JWT Bearer
           /* builder.Services.AddSwaggerGen(c =>
            {
                c.AddSecurityDefinition("Bearer",
                    new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                    {
                        Name = "Authorization",
                        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
                        Scheme = "Bearer",
                        BearerFormat = "JWT",
                        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                        Description = "JWT Authorization header using the Bearer scheme."
                    });*/







                builder.Services.AddSwaggerGen(options =>
                {
                    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                    {
                        Name = "Authorization",
                        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                        Description = "Enter your JWT token"
                    });

                    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
                });








                

            // Identity
            //   builder.Services.AddIdentity<User, IdentityRole>()
            //     .AddEntityFrameworkStores<DepiDbContext>();
            builder.Services.AddIdentity<User, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false;
            })
            .AddEntityFrameworkStores<DepiDbContext>()
              .AddDefaultTokenProviders();

            // JWT Authentication
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultScheme =
                    JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.SaveToken = true;
                options.RequireHttpsMetadata = false;

                options.TokenValidationParameters =
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],

                        ValidateAudience = true,
                        ValidAudience = builder.Configuration["Jwt:Audience"],

                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(
                                builder.Configuration["Jwt:Key"]!
                            )
                        ),

                        ValidateLifetime = true
                    };
            });


            builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings")
);

            builder.Services.AddScoped<IEmailService, EmailService>();

            var app = builder.Build();

            // Create Roles
            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();

                string[] roles =
                {
                    "Patient",
                    "Doctor",
                    "Receptionist",
                    "Manager"
                };

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        await roleManager.CreateAsync(
                            new IdentityRole(role)
                        );
                    }
                }
            }


            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;

                var userManager =
                    services.GetRequiredService<UserManager<User>>();

                var roleManager =
                    services.GetRequiredService<RoleManager<IdentityRole>>();

                var configuration = services.GetRequiredService<IConfiguration>();

                const string managerRole = "Manager";

                // Make sure Manager role exists
                if (!await roleManager.RoleExistsAsync(managerRole))
                {
                    throw new Exception("Manager role does not exist.");
                }

                // Read manager data from User Secrets
                var email = configuration["InitialManager:Email"];
                var password = configuration["InitialManager:Password"];
                var fullName = configuration["InitialManager:FullName"];

                if (string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(password) ||
                    string.IsNullOrWhiteSpace(fullName))
                {
                    throw new Exception(
                        "Initial Manager configuration is missing.");
                }

                // Check if manager account already exists
                var manager = await userManager.FindByEmailAsync(email);

                if (manager == null)
                {
                    manager = new User
                    {
                        FullName = fullName,
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    var createResult = await userManager.CreateAsync(
                        manager, password);

                    if (!createResult.Succeeded)
                    {
                        var errors = string.Join(
                            ", ",
                            createResult.Errors.Select(e => e.Description));

                        throw new Exception(
                            $"Could not create Manager account: {errors}");
                    }
                }

                // Assign Manager role if it is not already assigned
                if (!await userManager.IsInRoleAsync(manager, managerRole))
                {
                    var roleResult = await userManager.AddToRoleAsync(
                        manager, managerRole);

                    if (!roleResult.Succeeded)
                    {
                        var errors = string.Join(
                            ", ",
                            roleResult.Errors.Select(e => e.Description));

                        throw new Exception(
                            $"Could not assign Manager role: {errors}");
                    }
                }
            }


            // HTTP Request Pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
