using HotelBooking.Data;
using HotelBooking.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminRoomTypesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminRoomTypesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var roomTypes = await _context.RoomTypes
                .Include(rt => rt.Rooms)
                .OrderBy(rt => rt.Id)
                .ToListAsync();

            return View(roomTypes);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoomType roomType)
        {
            ModelState.Remove("Rooms");

            if (!ModelState.IsValid)
            {
                return View(roomType);
            }

            _context.RoomTypes.Add(roomType);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Tipul de cameră a fost adăugat cu succes.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var roomType = await _context.RoomTypes.FindAsync(id);

            if (roomType == null)
            {
                return NotFound();
            }

            return View(roomType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, RoomType roomType)
        {
            if (id != roomType.Id)
            {
                return NotFound();
            }

            ModelState.Remove("Rooms");

            if (!ModelState.IsValid)
            {
                return View(roomType);
            }

            try
            {
                _context.RoomTypes.Update(roomType);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.RoomTypes.AnyAsync(rt => rt.Id == roomType.Id))
                {
                    return NotFound();
                }

                throw;
            }

            TempData["SuccessMessage"] = "Tipul de cameră a fost modificat cu succes.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var roomType = await _context.RoomTypes
                .Include(rt => rt.Rooms)
                .FirstOrDefaultAsync(rt => rt.Id == id);

            if (roomType == null)
            {
                return NotFound();
            }

            return View(roomType);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var roomType = await _context.RoomTypes
                .Include(rt => rt.Rooms)
                .FirstOrDefaultAsync(rt => rt.Id == id);

            if (roomType == null)
            {
                return NotFound();
            }

            if (roomType.Rooms.Any())
            {
                TempData["ErrorMessage"] = "Tipul de cameră nu poate fi șters deoarece există camere asociate.";
                return RedirectToAction(nameof(Index));
            }

            _context.RoomTypes.Remove(roomType);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Tipul de cameră a fost șters cu succes.";
            return RedirectToAction(nameof(Index));
        }
    }
}