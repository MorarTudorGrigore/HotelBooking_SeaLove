using HotelBooking.Data;
using HotelBooking.Models;
using HotelBooking.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBooking.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
        {
            var reservationsQuery = _context.Reservations.AsQueryable();

            if (startDate.HasValue)
                reservationsQuery = reservationsQuery.Where(r => r.CreatedAt >= startDate.Value);

            if (endDate.HasValue)
                reservationsQuery = reservationsQuery.Where(r => r.CreatedAt <= endDate.Value.AddDays(1));

            var model = new AdminDashboardViewModel
            {
                StartDate = startDate,
                EndDate = endDate,

                TotalRooms = await _context.Rooms.CountAsync(),
                AvailableRooms = await _context.Rooms.CountAsync(r => r.IsAvailable),
                TotalReviews = await _context.Reviews.CountAsync(),

                TotalReservations = await reservationsQuery.CountAsync(),
                ConfirmedReservations = await reservationsQuery.CountAsync(r => r.Status == ReservationStatus.Confirmed),
                CompletedReservations = await reservationsQuery.CountAsync(r => r.Status == ReservationStatus.Completed),
                CancelledReservations = await reservationsQuery.CountAsync(r => r.Status == ReservationStatus.Cancelled),
                TotalRevenueFromCompletedReservations = await reservationsQuery
                    .Where(r => r.Status == ReservationStatus.Completed)
                    .SumAsync(r => (decimal?)r.TotalPrice) ?? 0,

                TopFavoriteRooms = _context.Favorites
                    .Include(f => f.Room)
                        .ThenInclude(r => r.RoomTypeNavigation)
                    .AsEnumerable()
                    .GroupBy(f => f.RoomId)
                    .Select(g => new AdminDashboardViewModel.RoomFavoriteCount
                    {
                        RoomName = g.First().Room.Name,
                        RoomType = g.First().Room.RoomTypeNavigation?.Name ?? "",
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.Count)
                    .Take(3)
                    .ToList()
            };

            return View(model);
        }
    }
}