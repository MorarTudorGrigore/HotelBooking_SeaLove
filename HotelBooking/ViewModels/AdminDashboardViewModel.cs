namespace HotelBooking.ViewModels
{
    public class AdminDashboardViewModel
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public int TotalRooms { get; set; }
        public int AvailableRooms { get; set; }
        public int TotalReservations { get; set; }
        public int ConfirmedReservations { get; set; }
        public int CompletedReservations { get; set; }
        public int CancelledReservations { get; set; }
        public int TotalReviews { get; set; }
        public decimal TotalRevenueFromCompletedReservations { get; set; }
        public List<RoomFavoriteCount> TopFavoriteRooms { get; set; } = new();

        public class RoomFavoriteCount
        {
            public string RoomName { get; set; } = string.Empty;
            public string RoomType { get; set; } = string.Empty;
            public int Count { get; set; }
        }
    }
}