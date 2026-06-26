using System.ComponentModel.DataAnnotations;

namespace HotelBooking.ViewModels
{
    public class ReservationCreateViewModel
    {
        public int RoomId { get; set; }

        public string RoomName { get; set; } = string.Empty;

        public decimal PricePerNight { get; set; }

        [Required(ErrorMessage = "Data de check-in este obligatorie.")]
        [DataType(DataType.Date)]
        public DateTime CheckInDate { get; set; }

        [Required(ErrorMessage = "Data de check-out este obligatorie.")]
        [DataType(DataType.Date)]
        public DateTime CheckOutDate { get; set; }

        [Required(ErrorMessage = "Numărul de persoane este obligatoriu.")]
        [Range(1, 20, ErrorMessage = "Numărul de persoane trebuie să fie între 1 și 20.")]
        public int NumberOfGuests { get; set; }

        public int Capacity { get; set; }

        public decimal TotalPrice { get; set; }
    }
}