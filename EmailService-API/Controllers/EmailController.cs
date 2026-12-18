using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using EmailService_API.Models;
using EmailService_API.Services;
using Microsoft.AspNetCore.Authorization;

namespace EmailService_API.Controllers
{
    [Authorize]
    [Route("[controller]")]
    [ApiController]
    public class EmailController : ControllerBase
    {
        private readonly ISolaceMessagePublisher publisher;
        private readonly ILogger<EmailController> logger;

        public EmailController(ISolaceMessagePublisher publisher, ILogger<EmailController> logger)
        {
            this.publisher = publisher;
            this.logger = logger;
        }

        [HttpPost]
        [Route("SendEmail")]
        public IActionResult SendEmail([FromBody] EnqueueIncomingMessage message)
        {
            try
            {
                publisher.Publish(message);
                if (string.IsNullOrWhiteSpace(message.IdempotencyKey))
                {
                    logger.LogInformation("Published email request to Solace.");
                }
                else
                {
                    logger.LogInformation(
                        "Published email request to Solace with idempotency key {IdempotencyKey}.",
                        message.IdempotencyKey);
                }

                return Ok("Email Queued.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to publish email message to Solace.");
                return StatusCode(StatusCodes.Status500InternalServerError, "Failed to send email.");
            }
        }
        
        [HttpGet]
        [Route("StatusCheck")]
        public IActionResult StatusCheck()
        {
            return Ok();
        }
    }
}
