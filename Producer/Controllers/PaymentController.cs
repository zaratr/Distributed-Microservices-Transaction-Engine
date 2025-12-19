using Microsoft.AspNetCore.Mvc;
using Producer.Services;
using Shared;

namespace Producer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly MessageProducer _messageProducer;

        public PaymentController(MessageProducer messageProducer)
        {
            _messageProducer = messageProducer;
        }

        [HttpPost]
        public IActionResult CreatePayment([FromBody] PaymentRequest request)
        {
            if (request.Amount < 0)
                return BadRequest("Amount must be positive.");

            // Basic validation passed
            _messageProducer.SendMessage(request);

            return Accepted(new { 
                Status = "Accepted", 
                Message = "Payment request has been queued for processing.", 
                RequestId = request.Id 
            });
        }
    }
}
