using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using TTMaryWebAPI.Data;
using TTMaryWebAPI.Model;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.AspNetCore.Hosting;

namespace TTMaryWebAPI.Controllers
{
    public class PaymentTypeController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public PaymentTypeController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }


        [HttpGet("GetPaymentTypes")]
        public async Task<IActionResult> GetAll()
        {
            var paymentTypes = await _context.Payments
                .Select(p => new
                {
                    p.Id,
                    p.Type,
                    p.PaymentName,
                    p.Name,
                    p.PhoneNo,
                    p.BankAccountNo,
                    p.PaymentIconBase64,
                    p.QRCodeBase64,
                    p.CreatedOn,
                    p.ModifiedOn
                })
                .ToListAsync();

            return Ok(paymentTypes);
        }
    }
}
