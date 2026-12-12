using Microsoft.AspNetCore.Mvc;
using MimeKit;
using MailKit.Security;
using MyApp1.Services.Interfaces;
using MailKit.Net.Smtp;

namespace MyApp1.Services
{
    public class EmailSenderService : IEmailSenderService
    {
        private readonly IConfiguration _configuration;

        public EmailSenderService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task MailSender(string emailRec, string nameRec, string subject, string htmlMessage)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_configuration["Credentials:SenderName"], _configuration["Credentials:SenderEmail"]!));
            message.To.Add(MailboxAddress.Parse(emailRec));

            message.Subject = subject;
            var builder = new BodyBuilder { HtmlBody = htmlMessage};
            message.Body = builder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_configuration["Credentials:SMTP:Host"]!, int.Parse(_configuration["Credentials:SMTP:Port"]!), SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_configuration["Secrets:SMTPSecrets:Username"]!, _configuration["Secrets:SMTPSecrets:Password"]!);
            await client.DisconnectAsync(true);
        }
    }
}
