using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DepiProject.Data;
using DepiProject.Model;
using DepiProject.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.IntegrationTests;

public class SecurityTests(ClinicFixture clinic) : IClassFixture<ClinicFixture>
{
    private const string Protected = "/api/Manager/doctor-applications/pending";
    private async Task<string> Account(string label, bool privileged = false)
    {
        using var scope = clinic.OpenScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var email = label + "@sec.invalid";
        var user = new User { FullName = label, Email = email, UserName = email };
        Assert.True((await users.CreateAsync(user, clinic.Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, privileged ? "Manager" : "Receptionist")).Succeeded);
        return email;
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, string action, object body) =>
        client.PostAsJsonAsync("/api/Auth/" + action, body);

    private async Task Login(HttpClient client, string email, string password)
    {
        using var result = await Post(client, "login", new { email, password });
        result.EnsureSuccessStatusCode();
        var json = await result.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", json.GetProperty("token").GetString());
    }

    private static async Task<JsonElement> Success(HttpClient client, string action, object body)
    {
        using var result = await Post(client, action, body);
        result.EnsureSuccessStatusCode();
        return await result.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task LockoutExpiresAndValidPasswordWorksAgain()
    {
        var email = await Account("lockout");
        using var client = clinic.OpenClient();
        for (var i = 1; i <= 5; i++)
        {
            using var failure = await Post(client, "login", new { email, password = "wrong" });
            Assert.Equal(i == 5 ? HttpStatusCode.TooManyRequests : HttpStatusCode.Unauthorized, failure.StatusCode);
        }
        using var locked = await Post(client, "login", new { email, password = clinic.Password });
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        await using var db = clinic.OpenContext();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        Assert.InRange(user.LockoutEnd!.Value, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(5));
        user.LockoutEnd = DateTimeOffset.UtcNow.AddSeconds(-1);
        await db.SaveChangesAsync();
        await Login(client, email, clinic.Password);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PreviouslyAuthorizedManagerSessionRequiresCurrentAccountAndRoles(bool deactivate)
    {
        var email = await Account("manager-" + deactivate, true);
        using var client = clinic.OpenClient();
        await Login(client, email, clinic.Password);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Protected)).StatusCode);
        using var scope = clinic.OpenScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = (await users.FindByEmailAsync(email))!;
        if (deactivate)
        {
            user.IsActive = false;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }
        else Assert.True((await users.RemoveFromRoleAsync(user, "Manager")).Succeeded);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Protected)).StatusCode);
    }

    [Fact]
    public async Task BootstrapLeavesMatchingOrdinaryAccountUnprivileged()
    {
        var email = await Account("bootstrap");
        using var scope = clinic.OpenScope();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["InitialManager:Email"] = email, ["InitialManager:FullName"] = "Initial",
            ["InitialManager:Password"] = clinic.Password }).Build();
        await ManagerBootstrap.CreateInitialAsync(scope.ServiceProvider, config);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var roles = await users.GetRolesAsync((await users.FindByEmailAsync(email))!);
        Assert.Equal("Receptionist", Assert.Single(roles));
    }

    [Fact]
    public async Task RequestsAndResendsSharePersistentDeliveryLimits()
    {
        var email = await Account("limits");
        using var client = clinic.OpenClient();
        var known = await Success(client, "forgot-password", new { email });
        var unknown = await Success(client, "forgot-password", new { email = "absent@sec.invalid" });
        Assert.Equal(known.EnumerateObject().Select(p => p.Name), unknown.EnumerateObject().Select(p => p.Name));
        Assert.Equal(known.GetProperty("message").GetString(), unknown.GetProperty("message").GetString());
        Assert.Equal(known.GetProperty("expiresInMinutes").GetInt32(), unknown.GetProperty("expiresInMinutes").GetInt32());
        Assert.NotEqual(Guid.Empty, unknown.GetProperty("requestId").GetGuid());
        var requestId = known.GetProperty("requestId").GetGuid();
        await Success(client, "forgot-password", new { email });
        await Success(client, "resend-otp", new { requestId });
        Assert.Single(clinic.Mailbox.Codes(email));
        await using var db = clinic.OpenContext();
        for (int sends = 1; sends <= 3; sends++)
        {
            await db.PasswordResetOtps.Where(x => x.RequestId == requestId).ExecuteUpdateAsync(
                s => s.SetProperty(x => x.LastSentAtUtc, DateTime.UtcNow.AddMinutes(-2)));
            await Success(client, "resend-otp", new { requestId });
        }
        Assert.Equal(3, clinic.Mailbox.Codes(email).Length);
    }

    [Fact]
    public async Task ExpiredAndExhaustedCodesCannotIssueProofs()
    {
        using var client = clinic.OpenClient();
        foreach (bool expired in new[] { true, false })
        {
            var email = await Account("code-" + expired);
            var start = await Success(client, "forgot-password", new { email });
            var requestId = start.GetProperty("requestId").GetGuid();
            var code = Assert.Single(clinic.Mailbox.Codes(email));
            await using var db = clinic.OpenContext();
            if (expired)
                await db.PasswordResetOtps.Where(x => x.RequestId == requestId).ExecuteUpdateAsync(
                    s => s.SetProperty(x => x.ExpiresAtUtc, DateTime.UtcNow.AddSeconds(-1)));
            else
            {
                var wrong = code == "000000" ? "000001" : "000000";
                for (int i = 0; i < 5; i++)
                    Assert.Equal(HttpStatusCode.BadRequest, (await Post(client, "verify-otp", new { requestId, otp = wrong })).StatusCode);
                Assert.Equal(5, (await db.PasswordResetOtps.SingleAsync(x => x.RequestId == requestId)).FailedAttempts);
            }
            using var denied = await Post(client, "verify-otp", new { requestId, otp = code });
            Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
        }
    }
}

public class ResetProofTests(ClinicFixture clinic) : IClassFixture<ClinicFixture>
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PasswordResetRequiresLiveIndependentProofAndCommitsOnce(bool expire)
    {
        using var client = clinic.OpenClient();
        var email = $"reset-{expire}@sec.invalid";
        using var scope = clinic.OpenScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User { UserName = email, Email = email, FullName = "Reset test" };
        Assert.True((await users.CreateAsync(user, clinic.Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, "Manager")).Succeeded);
        using var signedIn = clinic.OpenClient();
        var login = await signedIn.PostAsJsonAsync("/api/Auth/login", new { email, password = clinic.Password });
        login.EnsureSuccessStatusCode();
        signedIn.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());

        await using var db = clinic.OpenContext();
        var start = await client.PostAsJsonAsync("/api/Auth/forgot-password", new { email });
        var requestId = (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("requestId").GetGuid();
        var verified = await client.PostAsJsonAsync("/api/Auth/verify-otp", new { requestId, otp = clinic.Mailbox.Codes(email).Last() });
        verified.EnsureSuccessStatusCode();
        var proof = (await verified.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("resetProof").GetString()!;
        Assert.NotEqual(requestId.ToString(), proof);
        Assert.NotEqual(proof, (await db.PasswordResetOtps.AsNoTracking().SingleAsync(x => x.RequestId == requestId)).OtpHash);
        var newPassword = clinic.Password + "New";
        Task<HttpResponseMessage> Reset(string value) => client.PostAsJsonAsync("/api/Auth/reset-password",
            new { requestId, resetProof = value, newPassword, confirmPassword = newPassword });
        var missing = await client.PostAsJsonAsync("/api/Auth/reset-password", new { requestId, newPassword, confirmPassword = newPassword });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Reset("invalid")).StatusCode);
        if (expire)
        {
            await db.PasswordResetOtps.Where(x => x.RequestId == requestId).ExecuteUpdateAsync(s =>
                s.SetProperty(x => x.ResetTokenExpiresAtUtc, DateTime.UtcNow.AddSeconds(-1)));
            Assert.Equal(HttpStatusCode.BadRequest, (await Reset(proof)).StatusCode);
            return;
        }
        var other = await client.PostAsJsonAsync("/api/Auth/forgot-password", new { email = ClinicFixture.ManagerEmail });
        var otherId = (await other.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("requestId").GetGuid();
        var otherVerified = await client.PostAsJsonAsync("/api/Auth/verify-otp", new { requestId = otherId,
            otp = clinic.Mailbox.Codes(ClinicFixture.ManagerEmail).Last() });
        otherVerified.EnsureSuccessStatusCode();
        var crossAccount = await client.PostAsJsonAsync("/api/Auth/reset-password", new { requestId = otherId,
            resetProof = proof, newPassword, confirmPassword = newPassword });
        Assert.Equal(HttpStatusCode.BadRequest, crossAccount.StatusCode);
        var responses = await Task.WhenAll(Reset(proof), Reset(proof));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.BadRequest);
        Assert.Equal(HttpStatusCode.BadRequest, (await Reset(proof)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await signedIn.GetAsync("/api/Manager/doctor-applications/pending")).StatusCode);
        Assert.True((await client.PostAsJsonAsync("/api/Auth/login", new { email, password = newPassword })).IsSuccessStatusCode);
        Assert.False(await db.PasswordResetOtps.AnyAsync(x => x.User.Email == email && !x.ResetUsed));
    }
}

public class RecoveryRateLimitTests(ClinicFixture clinic) : IClassFixture<ClinicFixture>
{
    [Fact]
    public async Task RecoveryPartitionReturnsAnUnderstandable429()
    {
        using var client = clinic.OpenClient();
        var payload = new { requestId = Guid.NewGuid(), resetProof = "test", newPassword = clinic.Password,
            confirmPassword = clinic.Password };
        for (int i = 0; i < 30; i++)
        {
            using var response = await client.PostAsJsonAsync("/api/Auth/reset-password", payload);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        using var limited = await client.PostAsJsonAsync("/api/Auth/forgot-password", new { email = ClinicFixture.ManagerEmail });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Contains("Try again later", await limited.Content.ReadAsStringAsync());
        Assert.Empty(clinic.Mailbox.Codes(ClinicFixture.ManagerEmail));
    }
}
