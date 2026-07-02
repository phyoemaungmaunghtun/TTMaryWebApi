using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using TTMaryWebAPI.Data;
using TTMaryWebAPI.Model;

namespace TTMaryWebAPI.Controllers
{

    public class PurchaseController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public PurchaseController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost("PurchaseEbookOrVideo")]
        public async Task<IActionResult> PurchaseEbookOrVideo([FromBody] PurchaseRequestDto request)
        {
            //if (!ModelState.IsValid)
            //    return BadRequest("Invalid payload.");

            PromoCode promo = null;
            decimal finalAmount = request.Amount;

            if (!string.IsNullOrWhiteSpace(request.PromoCode))
            {
                promo = await _context.PromoCodes
                                     .FirstOrDefaultAsync(p => p.Code == request.PromoCode);

                if (promo == null)
                {
                    return BadRequest(new { success = false, message = "Promo code not found." });
                }

                if (promo.ExpiredDate < DateTime.Now)
                {
                    return BadRequest(new { success = false, message = "Promo code has expired." });
                }

                int usedCount = await _context.Purchases
                                             .CountAsync(p => p.PromoCodeId == promo.Id);

                if (usedCount >= promo.LimitedCount)
                {
                    return BadRequest(new { success = false, message = "Promo code usage limit reached." });
                }

                // ✅ Apply discount
                finalAmount = Math.Max(0, request.Amount - promo.DiscountAmount);
            }

            //decimal? totalTopup = await _context.Topups
            //    .Where(t => t.UserId == request.UserId && t.ApprovedDate != null)
            //    .SumAsync(t => (decimal?)t.Amount) ?? 0;
            Item item = await _context.Items.FirstOrDefaultAsync(u => u.Id.ToString() == request.ItemId);

            if (item == null)
            {
                return BadRequest(new { success = false, message = "File/Video does not exist." });
            }

            AppUser user = await _context.AppUsers
                .FirstOrDefaultAsync(u => u.UserId.ToString() == request.UserId);

            if(user!= null)
            {
                if (user.Cash_Balance < finalAmount)
                {
                    return BadRequest(new { success = false, message = $"Insufficient balance. Your current balance is {user.Cash_Balance}." });
                   // return BadRequest($"Insufficient balance. Your current balance is {user.Cash_Balance}.");
                }
            }
            else
            {
                return BadRequest(new { success = false, message = "User does not exist." });
               // return BadRequest("User does not exist.");
            }

            var purchase = new Purchase
            {
                UserId = request.UserId,
                FileId = request.ItemId,
                PurchaseDate = DateTime.Now,
                Amount = finalAmount,
                PromoCodeId = promo?.Id
            };

            // If the table is empty, force Id = 1
            if (!_context.Purchases.Any())
                purchase.Id = 1;          // MySQL accepts explicit value == 1

            _context.Purchases.Add(purchase);
            await _context.SaveChangesAsync();

            // update user 's cash balance
            user.Cash_Balance = user.Cash_Balance - finalAmount;
            user.ModifiedOn = DateTime.Now;

            _context.AppUsers.Update(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Purchase successful",
                purchaseId = purchase.Id,
                appliedPromo = promo?.Code
            });
        }
    }
}
