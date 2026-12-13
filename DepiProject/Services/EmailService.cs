
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace DepiProject.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;

        public EmailService(IOptions<EmailSettings> settings)
        {
            _settings = settings.Value;
        }

        public async Task SendOtpAsync(string email, string otp)
        {
            using var message = new MailMessage();

            message.From = new MailAddress(
                _settings.FromEmail,
                _settings.FromName
            );

            message.To.Add(email);

            message.Subject = "MediCare - Password Reset Code";

            message.IsBodyHtml = true;

            message.Body = $@"
                <div style='font-family:Arial;'>
                    <h2>MediCare</h2>
                    <p>You requested to reset your password.</p>
                    <p>Your verification code is:</p>
                    <h1 style='letter-spacing:5px;'>{otp}</h1>
                    <p>This code expires in 5 minutes.</p>
                    <p>If you did not request this, ignore this email.</p>
                </div>
            ";

            using var smtp = new SmtpClient(
                _settings.Host,
                _settings.Port
            );

            smtp.Credentials = new NetworkCredential(
                _settings.UserName,
                _settings.Password
            );

            smtp.EnableSsl = _settings.EnableSsl;

            await smtp.SendMailAsync(message);
        }
    }
}
