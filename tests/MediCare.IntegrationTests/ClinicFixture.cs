using System.Security.Cryptography;
using DepiProject;
using DepiProject.Data;
using DepiProject.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

// Each class creates a database on the same LocalDB instance. Keep fixture setup/teardown
// sequential; individual tests still exercise concurrent requests against their own database.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace MediCare.IntegrationTests;

public sealed class ClinicFixture : IAsyncLifetime
{
    // Neither the server nor database name can come from application or machine settings.
    private const string Server = @"(localdb)\MSSQLLocalDB";
    private readonly string database = "MediCare_ARC01_" + Guid.NewGuid().ToString("N");
    private bool created;
    private WebApplicationFactory<Program>? host;

    public sealed class ClinicClock : TimeProvider
    {
        public DateTimeOffset? FixedUtc { get; set; }
        public override DateTimeOffset GetUtcNow() => FixedUtc ?? DateTimeOffset.UtcNow;
    }

    public ClinicClock Clock { get; } = new();
    public TestMailbox Mailbox { get; } = new();
    public const string ManagerEmail = "manager@arc01.invalid";
    public string Password { get; } = "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(20));

    private string Connection(string catalog) => new SqlConnectionStringBuilder
    {
        DataSource = Server,
        InitialCatalog = catalog,
        IntegratedSecurity = true,
        TrustServerCertificate = true,
        Pooling = false
    }.ConnectionString;

    public DepiDbContext OpenContext() =>
        new(new DbContextOptionsBuilder<DepiDbContext>().UseSqlServer(Connection(database)).Options);

    public IServiceScope OpenScope() => host!.Services.CreateScope();

    public HttpClient OpenClient() => host!.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = false
    });

    public WebApplicationFactory<Program> OpenDevelopmentHost() =>
        host!.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));

    public WebSocketClient CreateWebSocketClient() => host!.Server.CreateWebSocketClient();

    public async Task InitializeAsync()
    {
        // CREATE fails on collision. Only a successful CREATE confers cleanup ownership.
        await using var admin = new SqlConnection(Connection("master"));
        await admin.OpenAsync();
        await using var create = admin.CreateCommand();
        create.CommandText = $"CREATE DATABASE [{database}]";
        await create.ExecuteNonQueryAsync();
        created = true;
        try
        {
            await using var db = OpenContext();
            await db.Database.MigrateAsync(); // Program bootstraps roles before it accepts requests.
            host = new TestHost(Connection(database), Password, Mailbox, Clock);
            using var client = OpenClient(); // Complete bootstrap before any test inspects SQL.
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    // Transfer only this freshly created LocalDB to the developer after the complete demo passes.
    internal void KeepDemo(Guid run)
    {
        if (!created || run == Guid.Empty) throw new InvalidOperationException();
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MediCare", "Demos", run.ToString("N"));
        Directory.CreateDirectory(folder);
        using (var output = File.Open(Path.Combine(folder, "accounts.json"), FileMode.CreateNew))
            System.Text.Json.JsonSerializer.Serialize(output, new
            {
                Database = database, Password, Manager = ManagerEmail,
                Doctor = "doctor@demo.invalid", Patient = "patient@demo.invalid",
                Receptionist = "desk@demo.invalid",
                Documents = Path.Combine(Path.GetTempPath(), database, "clinical")
            }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        created = false;
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (host is not null)
                await host.DisposeAsync();
        }
        finally
        {
            if (created)
            {
                await using var db = OpenContext();
                await db.Database.EnsureDeletedAsync();
                created = false;
            }
        }
    }

    private sealed class TestHost(string connection, string password, TestMailbox mailbox, TimeProvider clock) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ClinicalDocuments:StoragePath"] = Path.Combine(Path.GetTempPath(), new SqlConnectionStringBuilder(connection).InitialCatalog, "clinical"),
                    ["ConnectionStrings:DefaultConnection"] = connection,
                    ["InitialManager:Enabled"] = "true",
                    ["InitialManager:Email"] = ManagerEmail,
                    ["InitialManager:FullName"] = "ARC Manager",
                    ["InitialManager:Password"] = password,
                    ["Jwt:Issuer"] = "arc01-host",
                    ["Jwt:Audience"] = "arc01-client",
                    ["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                    ["Otp:HashKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                    ["SendGrid:Enabled"] = "false",
                    ["Twilio:Enabled"] = "false",
                    ["AiAssistant:Enabled"] = "false",
                    ["Notifications:PollSeconds"] = "300"
                });
            });
            builder.ConfigureTestServices(services =>
            {
                // Check the host's real EF registration before even the bootstrap role query.
                services.ConfigureDbContext<DepiDbContext>(options =>
                {
                    var sql = options.Options.Extensions.OfType<RelationalOptionsExtension>().Single();
                    if (sql.Connection is not null || sql.ConnectionString != connection)
                        throw new InvalidOperationException("Refusing a database outside the test fixture.");
                });
                services.AddDataProtection().UseEphemeralDataProtectionProvider();
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(clock);
                services.RemoveAll<IEmailService>();
                services.AddSingleton<IEmailService>(mailbox);
            });
        }
    }

    public sealed class TestMailbox : IEmailService
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<string>> messages = new();
        public Task SendOtpAsync(string email, string otp)
        {
            var inbox = messages.GetOrAdd(email, _ => []);
            lock (inbox) inbox.Add(otp);
            return Task.CompletedTask;
        }
        public string[] Codes(string email)
        {
            if (!messages.TryGetValue(email, out var inbox)) return [];
            lock (inbox) return inbox.ToArray();
        }
    }
}
