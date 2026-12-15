using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using DepiProject.Data;
using DepiProject.Model;
using DepiProject.Services;
using MediCare.Data.Directory;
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

            builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);

            // Controllers
            builder
                .Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                });

            builder.Services.AddEndpointsApiExplorer();

            // Database
            builder.Services.AddDbContext<DepiDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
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
                                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                                {
                                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                    Id = "Bearer",
                                },
                            },
                            Array.Empty<string>()
                        },
                    }
                );
            });

            // Identity
            //   builder.Services.AddIdentity<User, IdentityRole>()
            //     .AddEntityFrameworkStores<DepiDbContext>();
            builder
                .Services.AddIdentity<User, IdentityRole>(options =>
                {
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                    options.User.RequireUniqueEmail = true;
                    options.SignIn.RequireConfirmedEmail = false;
                })
                .AddEntityFrameworkStores<DepiDbContext>()
                .AddDefaultTokenProviders();

            // JWT Authentication
            builder
                .Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;

                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;

                    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            if (
                                !string.IsNullOrEmpty(accessToken)
                                && context.HttpContext.Request.Path.StartsWithSegments(
                                    "/api/hubs/notifications"
                                )
                            )
                            {
                                context.Token = accessToken;
                            }
                            return Task.CompletedTask;
                        },
                        OnTokenValidated = SessionValidation.ValidateAsync,
                    };
                    options.SaveToken = true;
                    options.RequireHttpsMetadata = false;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],

                        ValidateAudience = true,
                        ValidAudience = builder.Configuration["Jwt:Audience"],

                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)
                        ),

                        ValidateLifetime = true,
                    };
                });

            builder.Services.Configure<EmailSettings>(
                builder.Configuration.GetSection("EmailSettings")
            );
            builder.Services.Configure<SendGridOptions>(
                builder.Configuration.GetSection("SendGrid")
            );
            builder.Services.Configure<TwilioOptions>(
                builder.Configuration.GetSection("Twilio")
            );
            builder.Services.Configure<AiAssistantOptions>(
                builder.Configuration.GetSection("AiAssistant")
            );

            if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("GeminiDemo:Enabled"))
            {
                builder.Services.PostConfigure<AiAssistantOptions>(options =>
                    options.UseGeminiDemo(builder.Configuration["GeminiDemo:ApiKey"]));
            }

            builder.Services.AddRateLimiter(options =>
            {
                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new { Message = "Too many attempts. Try again later." },
                        token
                    );
                };
                foreach (var (policy, limit) in new[] { ("login", 40), ("recovery", 30), ("assistant", 20) })
                    options.AddPolicy(
                        policy,
                        http =>
                            RateLimitPartition.GetFixedWindowLimiter(
                                http.Connection.RemoteIpAddress?.ToString() ?? "local",
                                _ => new FixedWindowRateLimiterOptions
                                {
                                    PermitLimit = limit,
                                    Window = TimeSpan.FromMinutes(1),
                                }
                            )
                    );
            });
            builder.Services.AddSingleton(sp => new RecoveryCredentials(
                sp.GetRequiredService<IConfiguration>()["Otp:HashKey"]
                    ?? throw new InvalidOperationException("Recovery key is missing.")
            ));
            builder.Services.AddScoped<IPasswordRecovery, PasswordRecovery>();
            builder.Services.AddScoped<IRecoveryDelivery, RecoveryDelivery>();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddScoped<
                MediCare.Services.Scheduling.IScheduleRepository,
                MediCare.Data.Scheduling.ScheduleRepository
            >();
            builder.Services.AddScoped<MediCare.Services.Scheduling.SchedulingService>();
            builder.Services.AddScoped<
                MediCare.Services.Booking.IBookingStore,
                MediCare.Data.Booking.BookingStore
            >();
            builder.Services.AddScoped<
                MediCare.Services.Booking.IFollowUpEligibility,
                MediCare.Data.Clinical.FollowUpEligibility
            >();
            builder.Services.AddScoped<MediCare.Services.Booking.BookingService>();
            builder.Services.AddScoped<MediCare.Services.Booking.IAppointmentStore, MediCare.Data.Booking.AppointmentStore>();
            builder.Services.AddScoped<MediCare.Services.Booking.AppointmentManagement>();
            builder.Services.AddScoped<MediCare.Services.Operations.ILeaveStore, MediCare.Data.Operations.LeaveStore>();
            builder.Services.AddScoped<
                MediCare.Services.Operations.IDeskPatientStore,
                MediCare.Data.Operations.DeskPatientStore
            >();
            builder.Services.AddScoped<
                MediCare.Services.Operations.IDeskVisitStore,
                MediCare.Data.Operations.DeskVisitStore
            >();
            builder.Services.AddScoped<MediCare.Services.Operations.ClinicPatientService>();
            builder.Services.AddScoped<MediCare.Services.Operations.ClinicDayService>();
            builder.Services.AddScoped<MediCare.Services.Operations.AttendanceService>();
            builder.Services.AddScoped<
                MediCare.Services.Clinical.IClinicalStore,
                MediCare.Data.Clinical.ClinicalStore
                >();

            builder.Services.AddScoped<MediCare.Services.Clinical.IClinicalFileStore>(provider =>
            {
                var clinicalRoot = Path.GetFullPath(provider.GetRequiredService<IConfiguration>()["ClinicalDocuments:StoragePath"]
                    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "ClinicalDocuments"));
                var webRoot = builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
                var relativeRoot = Path.GetRelativePath(webRoot, clinicalRoot);
                if (!Path.IsPathRooted(relativeRoot) && relativeRoot != ".." &&
                    !relativeRoot.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                    throw new InvalidOperationException("Clinical storage must be outside the public web root.");
                return new MediCare.Data.Clinical.LocalClinicalFileStore(clinicalRoot);
            });

            builder.Services.AddScoped<MediCare.Services.Clinical.ClinicalService>();
            builder.Services.AddScoped<MediCare.Services.Finance.IFinanceStore, MediCare.Data.Finance.FinanceStore>();
            builder.Services.AddScoped<MediCare.Services.Finance.FinanceService>();
            builder.Services.AddScoped<MediCare.Services.Administration.IAdminAnalyticsStore, MediCare.Data.Administration.AdminAnalyticsStore>();
            builder.Services.AddScoped<MediCare.Services.Administration.AdminReportService>();
            builder.Services.AddScoped<MediCare.Services.Operations.LeaveService>();
            builder.Services.AddScoped<MediCare.Services.Operations.IContactStore, MediCare.Data.Operations.ContactStore>();
            builder.Services.AddScoped<MediCare.Services.Operations.ContactService>();
            builder.Services.AddScoped<Controllers.ScheduleWriteFilter>();
            builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
            builder.Services.AddScoped<IDoctorDirectoryService, DoctorDirectoryService>();
            builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            builder.Services.AddScoped<IEmailService, EmailService>();

            builder.Services.AddSignalR();
            builder.Services.AddHttpClient<
                MediCare.Services.Notifications.IEmailNotificationSender,
                SendGridEmailAdapter
            >();
            builder.Services.AddHttpClient<
                MediCare.Services.Notifications.ISmsNotificationSender,
                TwilioSmsAdapter
            >();
            builder.Services.AddHttpClient<
                MediCare.Services.Assistant.IAiAssistantProvider,
                OpenAiAssistantProvider
            >().ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(12));
            builder.Services.AddScoped<
                MediCare.Services.Notifications.INotificationStore,
                MediCare.Data.Notifications.NotificationStore
            >();
            builder.Services.AddScoped<MediCare.Services.Notifications.NotificationService>();
            builder.Services.AddScoped<MediCare.Services.Notifications.NotificationProcessor>();
            builder.Services.AddSingleton<
                MediCare.Services.Notifications.INotificationRealtimePublisher,
                Hubs.SignalRNotificationPublisher
            >();
            builder.Services.AddScoped<MediCare.Services.Assistant.AssistantService>();
            builder.Services.AddHostedService<NotificationBackgroundService>();

            var app = builder.Build();

            if (app.Environment.IsProduction())
            {
                foreach (var setting in new[] { "Jwt:Key", "Otp:HashKey" })
                    if (Encoding.UTF8.GetByteCount(app.Configuration[setting] ?? "") < 32)
                        throw new InvalidOperationException($"Configure a private {setting} of at least 32 bytes.");
                if (app.Configuration["WEBSITE_SITE_NAME"] != null &&
                    string.IsNullOrWhiteSpace(app.Configuration["ClinicalDocuments:StoragePath"]))
                    throw new InvalidOperationException("Azure requires an explicit persistent clinical storage path.");
            }

            // Create Roles
            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider.GetRequiredService<
                    RoleManager<IdentityRole>
                >();

                string[] roles = { "Patient", "Doctor", "Receptionist", "Manager" };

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
                await ManagerBootstrap.CreateInitialAsync(scope.ServiceProvider, app.Configuration);
            }

            // HTTP Request Pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            if (app.Environment.IsProduction()) app.UseHsts();
            app.UseHttpsRedirection();
            app.UseDefaultFiles();
            app.UseStaticFiles();

            app.UseRouting();
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            app.MapHub<Hubs.NotificationHub>("/api/hubs/notifications", o => o.CloseOnAuthenticationExpiration = true);
            app.MapGet("/api/health/ready", async (DepiDbContext db, CancellationToken ct) =>
                await db.Database.CanConnectAsync(ct) ? Results.Ok() : Results.StatusCode(503));
            app.MapFallback("/api/{**path}", () => Results.NotFound());
            app.MapFallbackToFile("index.html");

            app.Run();
        }
    }
}
