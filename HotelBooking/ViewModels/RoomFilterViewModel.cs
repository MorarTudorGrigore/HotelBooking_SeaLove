using HotelBooking.Models;
using System.ComponentModel.DataAnnotations;

namespace HotelBooking.ViewModels
{
    public class RoomFilterViewModel
    {
        [DataType(DataType.Date)]
        public DateTime? CheckInDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? CheckOutDate { get; set; }

        public int? Capacity { get; set; }

        public int? RoomTypeId { get; set; }

        public List<Room> Rooms { get; set; } = new List<Room>();
    }
}