using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Threading.Tasks;
using TTMaryWebAPI.Data;
using TTMaryWebAPI.Model;
using Microsoft.EntityFrameworkCore;
namespace TTMaryWebAPI.Controllers
{

    public class TopupController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public TopupController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost("Topup")]
        public async Task<IActionResult> Topup([FromBody] TopupRequestDto request)
        {
            try
            {
                // Ensure the base64 image is not empty
                if (string.IsNullOrWhiteSpace(request.uploadedImageBase64))
                    return BadRequest(new { success = false, message = "Image is required." });

                // Save the base64 image directly to the database (as a string)
                var topup = new Topup
                {
                    UserId = request.userId,
                    UploadedImage = request.uploadedImageBase64,  // Save the base64 string directly in the column
                    UploadedDate = DateTime.UtcNow,
                    Status = "Pending",
                    RejectedReason = ""
                   // Amount = request.Amount,
                  //  PaymentId = request.PaymentId
                };

                // If the table is empty, force Id = 1
                if (!_context.Topups.Any())
                    topup.Id = 1;          // MySQL accepts explicit value == 1

                _context.Topups.Add(topup);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Top-up submitted successfully.",
                    topupId = topup.Id
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message,
                    error = ex.ToString()
                });
            }
        }
    }
}
