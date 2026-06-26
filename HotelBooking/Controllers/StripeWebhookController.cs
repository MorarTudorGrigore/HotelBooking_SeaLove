using System.Text;
using HotelBooking.Data;
using HotelBooking.Models;
using HotelBooking.Models.Settings;
using HotelBooking.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace HotelBooking.Controllers
{
    [ApiController]
    [Route("api/stripe/webhook")]
    public class StripeWebhookController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly StripeSettings _stripeSettings;
        private readonly IEmailService _emailService;
        private readonly ILogger<StripeWebhookController> _logger;

        public StripeWebhookController(
            ApplicationDbContext context,
            IOptions<StripeSettings> stripeOptions,
            IEmailService emailService,
            ILogger<StripeWebhookController> logger)
        {
            _context = context;
            _stripeSettings = stripeOptions.Value;
            _emailService = emailService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Handle()
        {
            var json = await new StreamReader(HttpContext.Request.Body, Encoding.UTF8).ReadToEndAsync();

            try
            {
                var stripeSignature = Request.Headers["Stripe-Signature"];
                var stripeEvent = EventUtility.ConstructEvent(
                    json,
                    stripeSignature,
                    _stripeSettings.WebhookSecret);

                if (stripeEvent.Type == "checkout.session.completed")
                {
                    var session = stripeEvent.Data.Object as Session;

                    if (session != null &&
                        session.Metadata != null &&
                        session.Metadata.TryGetValue("reservationId", out var reservationIdString) &&
                        int.TryParse(reservationIdString, out var reservationId))
                    {
                        var reservation = await _context.Reservations
                            .Include(r => r.User)
                            .Include(r => r.Room)
                                .ThenInclude(room => room!.RoomTypeNavigation)
                            .FirstOrDefaultAsync(r => r.Id == reservationId);

                        if (reservation != null && reservation.Status == ReservationStatus.Pending)
                        {
                            reservation.Status = ReservationStatus.Confirmed;
                            reservation.PaymentIntentId = session.PaymentIntentId;
                            reservation.PaidAt = DateTime.Now;

                            await _context.SaveChangesAsync();

                            var roomTypeName = reservation.Room?.RoomTypeNavigation?.Name ?? "Cameră";
                            var roomName = reservation.Room?.Name ?? "Cameră";
                            var email = reservation.CustomerEmail ?? reservation.User?.Email;

                            _logger.LogInformation("Email detectat pentru rezervarea {ReservationId}: {Email}", reservation.Id, email);

                            var subject = "Confirmare rezervare - SeaLove Hotel";

                            var body = $@"
                                <h2>Rezervarea ta a fost confirmată</h2>
                                <p>Bună, {reservation.User?.FirstName ?? "client"}!</p>
                                <p>Plata a fost procesată cu succes, iar rezervarea ta este acum confirmată.</p>
                                <hr />
                                <p><strong>Cameră:</strong> {roomName}</p>
                                <p><strong>Tip cameră:</strong> {roomTypeName}</p>
                                <p><strong>Check-in:</strong> {reservation.CheckInDate:dd.MM.yyyy}</p>
                                <p><strong>Check-out:</strong> {reservation.CheckOutDate:dd.MM.yyyy}</p>
                                <p><strong>Număr persoane:</strong> {reservation.NumberOfGuests}</p>
                                <p><strong>Total:</strong> {reservation.TotalPrice:F2} RON</p>
                                <p><strong>Status:</strong> Confirmată</p>
                                <br />
                                <p>Îți mulțumim!</p>
                            ";

                            if (!string.IsNullOrWhiteSpace(email))
                            {
                                await _emailService.SendEmailAsync(email, subject, body);
                                _logger.LogInformation("Email trimis pentru rezervarea {ReservationId}", reservation.Id);
                            }
                            else
                            {
                                _logger.LogWarning("Nu exista email pentru rezervarea {ReservationId}", reservation.Id);
                            }
                        }
                    }
                }

                return Ok();
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Stripe webhook error");
                return BadRequest();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected webhook error");
                return StatusCode(500);
            }
        }
    }
}