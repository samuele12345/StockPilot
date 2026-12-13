using Microsoft.AspNetCore.Mvc;

namespace MyApp1.Services.Interfaces
{
    public interface IEmailSenderService
    {
        Task MailSender(string emailRec, string subject, string htmlMessage);
    }
}
