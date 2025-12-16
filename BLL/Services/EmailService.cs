using MimeKit;
using MailKit.Net.Smtp;

namespace OnlineCinema.Services
{
    public class EmailService
    {
        private readonly string _email = "vzakysillo11@gmail.com";
        private readonly string _password = "vaoj rtww pjlk ivlq";
        private readonly string _name = "Online Cinema";


        public void SendEmail(string to, string subject, string body)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_name, _email));
            message.To.Add(new MailboxAddress(_name, to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = body };



            var mailClient = new SmtpClient();
            mailClient.Connect("smtp.gmail.com", 587, false);
            mailClient.Authenticate(_email, _password);
            mailClient.Send(message);
        }

    }
}
