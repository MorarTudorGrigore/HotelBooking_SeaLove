using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelBooking.Models
{
    public class Reservation
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        public int RoomId { get; set; }
        public Room? Room { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime CheckInDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime CheckOutDate { get; set; }

        [Range(1, 20)]
        public int NumberOfGuests { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        [Required]
        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        [StringLength(100)]
        public string? PaymentProvider { get; set; }

        [StringLength(300)]
        public string? PaymentSessionId { get; set; }

        [StringLength(300)]
        public string? PaymentIntentId { get; set; }

        public DateTime? PaidAt { get; set; }

        [StringLength(256)]
        public string? CustomerEmail { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}