using Microsoft.AspNetCore.Identity.UI.Services;
using System.Net;
using System.Net.Mail;

namespace CodeRoom.Services.Implementations
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _config;

        public EmailSender(IConfiguration config)
        {
            _config = config;
        }
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)

        {

            var smtpServer = _config["EmailSettings:SmtpServer"];

            var smtpPort = int.Parse(_config["EmailSettings:SmtpPort"]);

            var senderEmail = _config["EmailSettings:SenderEmail"];

            var senderPassword = _config["EmailSettings:SenderPassword"];

            var senderName = _config["EmailSettings:SenderName"];



            var client = new SmtpClient(smtpServer, smtpPort)

            {

                Credentials = new NetworkCredential(senderEmail, senderPassword),

                EnableSsl = true

            };



            var mailMessage = new MailMessage

            {

                From = new MailAddress(senderEmail, senderName),

                Subject = subject,

                Body = htmlMessage,

                IsBodyHtml = true

            };



            mailMessage.To.Add(email);



            await client.SendMailAsync(mailMessage);

        }
    }
    
}
