using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using DepiProject.Data;
using DepiProject.Model;
using DepiProject.Services;
using MediCare.Data.Booking;
using MediCare.Data.Clinical;
using MediCare.Data.Directory;
using MediCare.Data.Operations;
using MediCare.Data.Persistence;
using MediCare.Data.Security;
using MediCare.Services.Directory;
using MediCare.Services.Persistence;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace DepiProject
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services
                .AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler =
                        ReferenceHandler.IgnoreCycles;
                });

            builder.Services.AddEndpointsApiExplorer();

            // CORS for local development only.
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("LocalSwagger", policy =>
                {
                    policy
                        .WithOrigins(
                            "https://localhost:7214",
                            "http://localhost:5001"
                        )
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });

            builder.Services.AddDbContext<DepiDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")
                )
            );

            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition(
                    "Bearer",
                    new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                    {
                        Name = "Authorization",
                        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                        Description = "Enter your JWT token",
                    }
                );

                options.AddSecurityRequirement(
                    new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
                    {
                        {
                            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                            {
                                Reference =
                                    new Microsoft.OpenApi.Models.OpenApiReference
                                    {
                                        Type =
                                            Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                        Id = "Bearer",
                                    },
                            },
                            Array.Empty<string>()
                        },
                    }
                );
            });

            builder.Services
                .AddIdentity<User, IdentityRole>(options =>
                {
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan =
                        TimeSpan.FromMinutes(5);
                    options.User.RequireUniqueEmail = true;
                    options.SignIn.RequireConfirmedEmail = false;
                })
                .AddEntityFrameworkStores<DepiDbContext>()
                .AddDefaultTokenProviders();

            builder.Services
                .AddAuthentication(options =>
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
                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = SessionValidation.ValidateAsync,
                    };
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
                            ValidateLifetime = true,
                        };
                });

            builder.Services.Configure<EmailSettings>(
                builder.Configuration.GetSection("EmailSettings")
            );

            builder.Services.AddRateLimiter(options =>
            {
                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.StatusCode =
                        StatusCodes.Status429TooManyRequests;

                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new { Message = "Too many attempts. Try again later." },
                        token
                    );
                };

                foreach (var (policy, limit) in new[]
                {
                    ("login", 40),
                    ("recovery", 30),
                })
                {
                    options.AddPolicy(
                        policy,
                        http =>
                            RateLimitPartition.GetFixedWindowLimiter(
                                http.Connection.RemoteIpAddress?.ToString()
                                    ?? "local",
                                _ => new FixedWindowRateLimiterOptions
                                {
                                    PermitLimit = limit,
                                    Window = TimeSpan.FromMinutes(1),
                                }
                            )
                    );
                }
            });

            builder.Services.AddSingleton(sp =>
                new RecoveryCredentials(
                    sp.GetRequiredService<IConfiguration>()["Otp:HashKey"]
                        ?? throw new InvalidOperationException(
                            "Recovery key is missing."
                        )
                )
            );

            builder.Services.AddScoped<IPasswordRecovery, PasswordRecovery>();
            builder.Services.AddScoped<IRecoveryDelivery, RecoveryDelivery>();
            builder.Services.AddSingleton(TimeProvider.System);

            builder.Services.AddScoped<
                MediCare.Services.Scheduling.IScheduleRepository,
                MediCare.Data.Scheduling.ScheduleRepository
            >();
            builder.Services.AddScoped<
                MediCare.Services.Scheduling.SchedulingService
            >();

            builder.Services.AddScoped<
                MediCare.Services.Booking.IBookingStore,
                MediCare.Data.Booking.BookingStore
            >();
            builder.Services.AddScoped<
                MediCare.Services.Booking.IFollowUpEligibility,
                MediCare.Services.Booking.FollowUpEligibility
            >();
            builder.Services.AddScoped<MediCare.Services.Booking.BookingService>();
            builder.Services.AddScoped<
                MediCare.Services.Booking.IAppointmentStore,
                MediCare.Data.Booking.AppointmentStore
            >();
            builder.Services.AddScoped<
                MediCare.Services.Booking.AppointmentManagement
            >();

            builder.Services.AddScoped<
                MediCare.Services.Operations.ILeaveStore,
                MediCare.Data.Operations.LeaveStore
            >();
            builder.Services.AddScoped<
                MediCare.Services.Operations.IDeskPatientStore,
                MediCare.Data.Operations.DeskPatientStore
            >();
            builder.Services.AddScoped<
                MediCare.Services.Operations.IDeskVisitStore,
                MediCare.Data.Operations.DeskVisitStore
            >();
            builder.Services.AddScoped<
                MediCare.Services.Operations.ClinicPatientService
            >();
            builder.Services.AddScoped<
                MediCare.Services.Operations.ClinicDayService
            >();
            builder.Services.AddScoped<
                MediCare.Services.Operations.AttendanceService
            >();

            builder.Services.AddScoped<
                MediCare.Services.Clinical.IClinicalStore,
                MediCare.Data.Clinical.ClinicalStore
            >();
            builder.Services.AddScoped<MediCare.Services.Clinical.IClinicalFileStore>(
                _ =>
                    new MediCare.Data.Clinical.LocalClinicalFileStore(
                        builder.Configuration["ClinicalDocuments:StoragePath"]
                            ?? Path.Combine(
                                builder.Environment.ContentRootPath,
                                "App_Data",
                                "ClinicalDocuments"
                            )
                    )
            );
            builder.Services.AddScoped<
                MediCare.Services.Clinical.ClinicalService
            >();

            builder.Services.AddScoped<
                MediCare.Services.Operations.LeaveService
            >();
            builder.Services.AddScoped<
                MediCare.Services.Operations.IContactStore,
                MediCare.Data.Operations.ContactStore
            >();
            builder.Services.AddScoped<
                MediCare.Services.Operations.ContactService
            >();

            builder.Services.AddScoped<Controllers.ScheduleWriteFilter>();
            builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
            builder.Services.AddScoped<IDoctorDirectoryService, DoctorDirectoryService>();
            builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            builder.Services.AddScoped<IEmailService, EmailService>();

            var app = builder.Build();

            // Create roles if they do not already exist.
            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider.GetRequiredService<
                    RoleManager<IdentityRole>
                >();

                string[] roles =
                {
                    "Patient",
                    "Doctor",
                    "Receptionist",
                    "Manager",
                };

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        await roleManager.CreateAsync(new IdentityRole(role));
                    }
                }
            }

            if (app.Configuration.GetValue<bool>("InitialManager:Enabled"))
            {
                using var scope = app.Services.CreateScope();
                await ManagerBootstrap.CreateInitialAsync(
                    scope.ServiceProvider,
                    app.Configuration
                );
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseCors("LocalSwagger");
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            app.Run();
        }
    }
}