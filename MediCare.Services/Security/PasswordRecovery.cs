namespace MediCare.Services.Security;

public interface IPasswordRecovery
{
    Task<Guid> RequestAsync(string email);
    Task<Guid> ResendAsync(Guid requestId);
    Task<string?> VerifyAsync(Guid requestId, string code);
    Task<bool> ResetAsync(Guid requestId, string proof, string password);
}

public interface IRecoveryDelivery
{
    Task SendAsync(string email, string code);
}

public static class RecoveryPolicy
{
    public const int CodeMinutes = 5;
    public const int ProofMinutes = 10;
    public const int AttemptLimit = 5;
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan SendWindow = TimeSpan.FromMinutes(15);
    public const int SendLimit = 3;
}
