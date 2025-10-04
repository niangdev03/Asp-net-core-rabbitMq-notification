namespace NotificationService.Services;

using System.Net;
using System.Net.Mail;

public class MailHogEmailService : IEmailService
{
    private readonly ILogger<MailHogEmailService> _logger;
    private readonly IConfiguration _configuration;

    public MailHogEmailService(ILogger<MailHogEmailService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task SendWelcomeEmailAsync(string toEmail, string firstName, string lastName)
    {
        try
        {
            var mailConfig = _configuration.GetSection("MailHog");
            
            var smtpClient = new SmtpClient(mailConfig["Host"] ?? "localhost")
            {
                Port = int.Parse(mailConfig["Port"] ?? "1025"),
                EnableSsl = false,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress("noreply@monapp.com", "Mon Application"),
                Subject = "Bienvenue sur notre plateforme !",
                Body = GenerateWelcomeEmailHtml(firstName, lastName),
                IsBodyHtml = true
            };

            mailMessage.To.Add(toEmail);

            await smtpClient.SendMailAsync(mailMessage);

            _logger.LogInformation($"✅ Email envoyé avec succès à {toEmail}");
        }
        catch (Exception ex)
        {
            _logger.LogError($"❌ Erreur lors de l'envoi de l'email: {ex.Message}");
            throw;
        }
    }

    private string GenerateWelcomeEmailHtml(string firstName, string lastName)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #4CAF50; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background-color: #f9f9f9; }}
        .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #777; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🎉 Bienvenue !</h1>
        </div>
        <div class='content'>
            <h2>Bonjour {firstName} {lastName},</h2>
            <p>Nous sommes ravis de vous accueillir sur notre plateforme !</p>
            <p>Votre inscription a été effectuée avec succès.</p>
            <p>Vous pouvez maintenant profiter de tous nos services.</p>
            <p><strong>Merci de nous faire confiance !</strong></p>
        </div>
        <div class='footer'>
            <p>© 2025 Mon Application - Tous droits réservés</p>
            <p>Cet email a été envoyé via MailHog</p>
        </div>
    </div>
</body>
</html>";
    }
}
