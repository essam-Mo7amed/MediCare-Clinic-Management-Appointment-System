using DepiProject.Data;
using DepiProject.Model;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Security;

public sealed class PasswordRecovery(DepiDbContext db, UserManager<User> users, IRecoveryDelivery delivery,
    TimeProvider clock, RecoveryCredentials credentials) : IPasswordRecovery
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    // Serialize all recovery transitions for this account, including fresh requests on different servers.
    private Task<User?> LockUserAsync(string id) => db.Users
        .FromSqlInterpolated($"SELECT * FROM [AspNetUsers] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
        .SingleOrDefaultAsync();

    private Task<string?> OwnerAsync(Guid id) => db.PasswordResetOtps.Where(x => x.RequestId == id)
        .Select(x => x.UserId).SingleOrDefaultAsync();

    public async Task<Guid> RequestAsync(string email)
    {
        var normalized = users.NormalizeEmail(email);
        var id = await db.Users.Where(u => u.NormalizedEmail == normalized).Select(u => u.Id).SingleOrDefaultAsync();
        return await IssueAsync(id, null);
    }

    public async Task<Guid> ResendAsync(Guid requestId) => await IssueAsync(await OwnerAsync(requestId), requestId);

    private async Task<Guid> IssueAsync(string? userId, Guid? previous)
    {
        var id = previous ?? Guid.NewGuid();
        if (userId == null) return previous ?? id;

        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = await LockUserAsync(userId);
        var requests = db.PasswordResetOtps.Where(x => x.UserId == userId);
        if (user?.IsActive != true || (previous.HasValue && !await requests.AnyAsync(x =>
            x.RequestId == previous && !x.OtpConsumed && !x.ResetUsed && x.ExpiresAtUtc > Now)))
            return previous ?? id;

        var now = Now;
        var cutoff = now - RecoveryPolicy.Cooldown;
        var window = now - RecoveryPolicy.SendWindow;
        if (await requests.AnyAsync(x => x.LastSentAtUtc > cutoff) ||
            await requests.CountAsync(x => x.LastSentAtUtc > window) >= RecoveryPolicy.SendLimit)
            return previous ?? id;

        await requests.Where(x => !x.ResetUsed).ExecuteUpdateAsync(s => s.SetProperty(x => x.ResetUsed, true));
        if (previous.HasValue)
        {
            var retiredId = Guid.NewGuid();
            await requests.Where(x => x.RequestId == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.RequestId, retiredId));
        }
        var code = RecoveryCredentials.NewCode();
        db.PasswordResetOtps.Add(new PasswordResetOtp { RequestId = id, UserId = userId,
            LastSentAtUtc = now, ExpiresAtUtc = now.AddMinutes(RecoveryPolicy.CodeMinutes), OtpHash = credentials.CodeDigest(id, code) });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        await delivery.SendAsync(user.Email!, code);
        return id;
    }

    private async Task<(User?, PasswordResetOtp?)> LockedRequestAsync(Guid id)
    {
        var owner = await OwnerAsync(id);
        if (owner == null) return (null, null);
        var user = await LockUserAsync(owner);
        if (user?.IsActive != true) return (null, null);
        return (user, await db.PasswordResetOtps.SingleOrDefaultAsync(x => x.RequestId == id && !x.ResetUsed));
    }

    public async Task<string?> VerifyAsync(Guid requestId, string code)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var (user, row) = await LockedRequestAsync(requestId);
        if (user == null || row == null || row.OtpConsumed || row.ExpiresAtUtc <= Now ||
            row.FailedAttempts >= RecoveryPolicy.AttemptLimit) return null;

        string? proof = null;
        if (RecoveryCredentials.Matches(credentials.CodeDigest(requestId, code), row.OtpHash))
        {
            proof = await users.GeneratePasswordResetTokenAsync(user);
            row.OtpConsumed = true;
            row.VerifiedAtUtc = Now;
            row.ResetTokenExpiresAtUtc = Now.AddMinutes(RecoveryPolicy.ProofMinutes);
            // Once verified this column holds only the digest of the Identity proof.
            row.OtpHash = RecoveryCredentials.ProofDigest(proof);
        }
        else
        {
            row.FailedAttempts++;
            row.OtpConsumed = row.FailedAttempts >= RecoveryPolicy.AttemptLimit;
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return proof;
    }

    public async Task<bool> ResetAsync(Guid requestId, string proof, string password)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var (user, row) = await LockedRequestAsync(requestId);
        if (user == null || row == null || !row.OtpConsumed || row.VerifiedAtUtc == null ||
            row.ResetTokenExpiresAtUtc == null || row.ResetTokenExpiresAtUtc <= Now ||
            !RecoveryCredentials.Matches(RecoveryCredentials.ProofDigest(proof), row.OtpHash))
            return false;

        if (!(await users.ResetPasswordAsync(user, proof, password)).Succeeded) return false;
        await db.PasswordResetOtps.Where(x => x.UserId == user.Id && !x.ResetUsed)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ResetUsed, true));
        await transaction.CommitAsync();
        return true;
    }
}
