using HotelBooking.Data;
using HotelBooking.Models;
using HotelBooking.Models.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe.Checkout;

namespace HotelBooking.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly StripeSettings _stripeSettings;

        public PaymentController(
            ApplicationDbContext context,
            IOptions<StripeSettings> stripeOptions)
        {
            _context = context;
            _stripeSettings = stripeOptions.Value;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCheckoutSession(int reservationId)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Room)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (reservation == null)
            {
                return NotFound();
            }

            if (reservation.Status != ReservationStatus.Pending)
            {
                return RedirectToAction("MyReservations", "Reservations");
            }

            var domainSuccessUrl = _stripeSettings.SuccessUrl;
            var domainCancelUrl = _stripeSettings.CancelUrl;

            var options = new SessionCreateOptions
            {
                Mode = "payment",
                SuccessUrl = domainSuccessUrl,
                CancelUrl = domainCancelUrl,
                CustomerEmail = reservation.CustomerEmail ?? reservation.User?.Email,
                PaymentMethodTypes = new List<string> { "card" },
                Metadata = new Dictionary<string, string>
                {
                    { "reservationId", reservation.Id.ToString() }
                },
                LineItems = new List<SessionLineItemOptions>
                {
                    new SessionLineItemOptions
                    {
                        Quantity = 1,
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = "ron",
                            UnitAmount = (long)(reservation.TotalPrice * 100),
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = $"Rezervare cameră - {reservation.Room?.Name ?? "Cameră"}",
                                Description = $"Check-in: {reservation.CheckInDate:dd.MM.yyyy}, Check-out: {reservation.CheckOutDate:dd.MM.yyyy}"
                            }
                        }
                    }
                }
            };

            var service = new SessionService();
            var session = await service.CreateAsync(options);

            reservation.PaymentProvider = "Stripe";
            reservation.PaymentSessionId = session.Id;
            await _context.SaveChangesAsync();

            return Redirect(session.Url!);
        }

        [HttpGet]
        public async Task<IActionResult> Success(string? session_id)
        {
            if (string.IsNullOrWhiteSpace(session_id))
            {
                return View();
            }

            var reservation = await _context.Reservations
                .Include(r => r.Room)
                .FirstOrDefaultAsync(r => r.PaymentSessionId == session_id);

            ViewBag.ReservationId = reservation?.Id;
            ViewBag.RoomName = reservation?.Room?.Name;

            return View();
        }

        [HttpGet]
        public IActionResult Cancel()
        {
            return View();
        }
    }
}