using HotelBooking.Data;
using HotelBooking.Models;
using HotelBooking.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Controllers
{
    [Authorize]
    public class ReservationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReservationsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Create(int roomId, DateTime? checkInDate, DateTime? checkOutDate)
        {
            var room = await _context.Rooms
                .Include(r => r.RoomTypeNavigation)
                .FirstOrDefaultAsync(r => r.Id == roomId);

            if (room == null)
            {
                return NotFound();
            }

            var roomDisplayName = room.Name;
            if (room.RoomTypeNavigation != null)
            {
                roomDisplayName = $"{room.Name} - {room.RoomTypeNavigation.Name}";
            }

            var finalCheckInDate = checkInDate?.Date ?? DateTime.Today;
            var finalCheckOutDate = checkOutDate?.Date ?? DateTime.Today.AddDays(1);

            if (finalCheckOutDate <= finalCheckInDate)
            {
                finalCheckOutDate = finalCheckInDate.AddDays(1);
            }

            var numberOfNights = (finalCheckOutDate - finalCheckInDate).Days;
            if (numberOfNights < 1)
            {
                numberOfNights = 1;
            }

            var model = new ReservationCreateViewModel
            {
                RoomId = room.Id,
                RoomName = roomDisplayName,
                PricePerNight = room.PricePerNight,
                Capacity = room.Capacity,
                CheckInDate = finalCheckInDate,
                CheckOutDate = finalCheckOutDate,
                NumberOfGuests = 1,
                TotalPrice = numberOfNights * room.PricePerNight
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReservationCreateViewModel model)
        {
            var room = await _context.Rooms
                .Include(r => r.RoomTypeNavigation)
                .FirstOrDefaultAsync(r => r.Id == model.RoomId);

            if (room == null)
            {
                return NotFound();
            }

            var roomDisplayName = room.Name;
            if (room.RoomTypeNavigation != null)
            {
                roomDisplayName = $"{room.Name} - {room.RoomTypeNavigation.Name}";
            }

            model.RoomName = roomDisplayName;
            model.PricePerNight = room.PricePerNight;
            model.Capacity = room.Capacity;

            if (model.CheckInDate.Date < DateTime.Today)
            {
                ModelState.AddModelError(nameof(model.CheckInDate), "Data de check-in nu poate fi în trecut.");
            }

            if (model.CheckOutDate.Date <= model.CheckInDate.Date)
            {
                ModelState.AddModelError(nameof(model.CheckOutDate), "Data de check-out trebuie să fie după check-in.");
            }

            if (model.NumberOfGuests > room.Capacity)
            {
                ModelState.AddModelError(nameof(model.NumberOfGuests),
                    $"Numărul maxim de persoane pentru această cameră este {room.Capacity}.");
            }

            var overlappingReservationExists = await _context.Reservations
                .AnyAsync(r => r.RoomId == model.RoomId
                            && r.Status != ReservationStatus.Cancelled
                            && model.CheckInDate.Date < r.CheckOutDate.Date
                            && model.CheckOutDate.Date > r.CheckInDate.Date);

            if (overlappingReservationExists)
            {
                ModelState.AddModelError(string.Empty, "Camera nu este disponibilă în intervalul selectat.");
            }

            var numberOfNights = (model.CheckOutDate.Date - model.CheckInDate.Date).Days;
            if (numberOfNights < 1)
            {
                numberOfNights = 1;
            }

            model.TotalPrice = numberOfNights * room.PricePerNight;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            var userId = _userManager.GetUserId(User);

            var reservation = new Reservation
            {
                UserId = userId!,
                RoomId = room.Id,
                CheckInDate = model.CheckInDate.Date,
                CheckOutDate = model.CheckOutDate.Date,
                NumberOfGuests = model.NumberOfGuests,
                TotalPrice = model.TotalPrice,
                Status = ReservationStatus.Pending,
                CreatedAt = DateTime.Now,
                PaymentProvider = "Stripe",
                CustomerEmail = user?.Email
            };

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Checkout), new { reservationId = reservation.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Checkout(int reservationId)
        {
            var userId = _userManager.GetUserId(User);

            var reservation = await _context.Reservations
                .Include(r => r.Room)
                    .ThenInclude(room => room!.RoomTypeNavigation)
                .FirstOrDefaultAsync(r => r.Id == reservationId && r.UserId == userId);

            if (reservation == null)
            {
                return NotFound();
            }

            if (reservation.Status != ReservationStatus.Pending)
            {
                return RedirectToAction(nameof(MyReservations));
            }

            return View(reservation);
        }

        public async Task<IActionResult> MyReservations()
        {
            var userId = _userManager.GetUserId(User);

            var reservations = await _context.Reservations
                .Include(r => r.Room)
                    .ThenInclude(room => room!.RoomTypeNavigation)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reservations);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);

            var reservation = await _context.Reservations
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

            if (reservation == null)
            {
                return NotFound();
            }

            if (reservation.Status == ReservationStatus.Confirmed ||
                reservation.Status == ReservationStatus.Pending)
            {
                reservation.Status = ReservationStatus.Cancelled;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(MyReservations));
        }
    }
}