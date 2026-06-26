using HotelBooking.Data;
using HotelBooking.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Controllers
{
    [Authorize]
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReviewsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Create(int roomId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            var room = await _context.Rooms
                .FirstOrDefaultAsync(r => r.Id == roomId);

            if (room == null)
            {
                return NotFound();
            }

            var hasCompletedReservation = await _context.Reservations
                .AnyAsync(r => r.UserId == user.Id &&
                               r.RoomId == roomId &&
                               r.Status == ReservationStatus.Completed);

            if (!hasCompletedReservation)
            {
                return Forbid();
            }

            var review = new Review
            {
                RoomId = room.Id,
                Room = room
            };

            ViewBag.RoomName = room.Name;

            return View(review);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Review review)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            var room = await _context.Rooms
                .FirstOrDefaultAsync(r => r.Id == review.RoomId);

            if (room == null)
            {
                return NotFound();
            }

            var hasCompletedReservation = await _context.Reservations
                .AnyAsync(r => r.UserId == user.Id &&
                               r.RoomId == review.RoomId &&
                               r.Status == ReservationStatus.Completed);

            if (!hasCompletedReservation)
            {
                return Forbid();
            }

            ModelState.Remove("UserId");
            ModelState.Remove("User");
            ModelState.Remove("Room");

            if (review.Rating < 1 || review.Rating > 5)
            {
                ModelState.AddModelError(nameof(review.Rating), "Ratingul trebuie să fie între 1 și 5.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.RoomName = room.Name;
                review.Room = room;
                return View(review);
            }

            review.UserId = user.Id;
            review.CreatedAt = DateTime.Now;

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return RedirectToAction("Details", "Rooms", new { id = review.RoomId });
        }
    }
}