using MediCare.Services.Security;

namespace DepiProject.Services;

public sealed class RecoveryDelivery(IEmailService mail, ILogger<RecoveryDelivery> logger) : IRecoveryDelivery
{
    public async Task SendAsync(string email, string code)
    {
        try { await mail.SendOtpAsync(email, code); }
        catch (Exception)
        {
            // Provider errors can contain recipient addresses. Keep the public response uniform.
            logger.LogWarning("Recovery email delivery failed.");
        }
    }
}
