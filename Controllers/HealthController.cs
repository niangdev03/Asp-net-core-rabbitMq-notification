namespace NotificationService.Controllers;

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new 
        { 
            status = "Notification Service opérationnel",
            service = "NotificationService",
            timestamp = DateTime.UtcNow,
            mailServer = "MailHog (localhost:1025)",
            messageQueue = "RabbitMQ (user_registered)"
        });
    }
}
