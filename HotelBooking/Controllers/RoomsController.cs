using HotelBooking.Data;
using HotelBooking.Models;
using HotelBooking.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Controllers
{
    public class RoomsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RoomsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(RoomFilterViewModel model)
        {
            var roomsQuery = _context.Rooms
                .Include(r => r.RoomTypeNavigation)
                .Where(r => r.IsAvailable)
                .AsQueryable();

            if (model.Capacity.HasValue)
            {
                roomsQuery = roomsQuery.Where(r => r.Capacity >= model.Capacity.Value);
            }

            if (model.RoomTypeId.HasValue)
            {
                roomsQuery = roomsQuery.Where(r => r.RoomTypeId == model.RoomTypeId.Value);
            }

            if (model.CheckInDate.HasValue && model.CheckOutDate.HasValue)
            {
                if (model.CheckInDate.Value.Date < DateTime.Today)
                {
                    ModelState.AddModelError(nameof(model.CheckInDate), "Data de check-in nu poate fi în trecut.");
                }

                if (model.CheckOutDate.Value.Date <= model.CheckInDate.Value.Date)
                {
                    ModelState.AddModelError(nameof(model.CheckOutDate), "Data de check-out trebuie să fie după check-in.");
                }

                if (ModelState.IsValid)
                {
                    roomsQuery = roomsQuery.Where(room =>
                        !_context.Reservations.Any(r =>
                            r.RoomId == room.Id &&
                            r.Status != ReservationStatus.Cancelled &&
                            model.CheckInDate.Value.Date < r.CheckOutDate &&
                            model.CheckOutDate.Value.Date > r.CheckInDate));
                }
            }

            model.Rooms = await roomsQuery
                .OrderBy(r => r.PricePerNight)
                .ToListAsync();

            ViewBag.RoomTypes = new SelectList(
                await _context.RoomTypes.ToListAsync(),
                "Id",
                "Name",
                model.RoomTypeId);

            return View(model);
        }

        public async Task<IActionResult> Details(int id, DateTime? checkInDate, DateTime? checkOutDate)
        {
            var room = await _context.Rooms
                .Include(r => r.RoomTypeNavigation)
                .Include(r => r.Reviews)
                    .ThenInclude(rv => rv.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
            {
                return NotFound();
            }

            ViewBag.CheckInDate = checkInDate?.ToString("yyyy-MM-dd");
            ViewBag.CheckOutDate = checkOutDate?.ToString("yyyy-MM-dd");

            return View(room);
        }
    }
}