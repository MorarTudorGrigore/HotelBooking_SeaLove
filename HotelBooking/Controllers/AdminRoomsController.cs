using HotelBooking.Data;
using HotelBooking.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminRoomsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminRoomsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var rooms = await _context.Rooms
                .Include(r => r.RoomTypeNavigation)
                .OrderBy(r => r.Id)
                .ToListAsync();

            return View(rooms);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.RoomTypes = new SelectList(
                await _context.RoomTypes.ToListAsync(),
                "Id",
                "Name");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Room room)
        {
            ModelState.Remove("RoomTypeNavigation");
            ModelState.Remove("Reservations");
            ModelState.Remove("Reviews");
            ModelState.Remove("Favorites");

            if (!await _context.RoomTypes.AnyAsync(rt => rt.Id == room.RoomTypeId))
            {
                ModelState.AddModelError(nameof(room.RoomTypeId), "Tipul camerei selectat nu există.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.RoomTypes = new SelectList(
                    await _context.RoomTypes.ToListAsync(),
                    "Id",
                    "Name",
                    room.RoomTypeId);

                return View(room);
            }

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var room = await _context.Rooms.FindAsync(id);

            if (room == null)
            {
                return NotFound();
            }

            ViewBag.RoomTypes = new SelectList(
                await _context.RoomTypes.ToListAsync(),
                "Id",
                "Name",
                room.RoomTypeId);

            return View(room);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Room room)
        {
            if (id != room.Id)
            {
                return NotFound();
            }

            ModelState.Remove("RoomTypeNavigation");
            ModelState.Remove("Reservations");
            ModelState.Remove("Reviews");
            ModelState.Remove("Favorites");

            if (!await _context.RoomTypes.AnyAsync(rt => rt.Id == room.RoomTypeId))
            {
                ModelState.AddModelError(nameof(room.RoomTypeId), "Tipul camerei selectat nu există.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.RoomTypes = new SelectList(
                    await _context.RoomTypes.ToListAsync(),
                    "Id",
                    "Name",
                    room.RoomTypeId);

                return View(room);
            }

            try
            {
                _context.Rooms.Update(room);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Rooms.AnyAsync(r => r.Id == room.Id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var room = await _context.Rooms
                .Include(r => r.RoomTypeNavigation)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
            {
                return NotFound();
            }

            return View(room);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var room = await _context.Rooms
                .Include(r => r.Reservations)
                .Include(r => r.Reviews)
                .Include(r => r.Favorites)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
            {
                return NotFound();
            }

            if (room.Reservations.Any() || room.Reviews.Any() || room.Favorites.Any())
            {
                TempData["ErrorMessage"] = "Camera nu poate fi ștearsă deoarece are rezervări, review-uri sau favorite asociate.";
                return RedirectToAction(nameof(Index));
            }

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}