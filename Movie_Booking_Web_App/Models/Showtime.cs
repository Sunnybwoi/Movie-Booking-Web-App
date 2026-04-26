using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Movie_Booking_Web_App.Models
{
    public class Showtime
    {
        public int Id { get; set; }

        // Gemini's original foreign keys
        public int MovieId { get; set; }
        public int CinemaId { get; set; }

        public DateTime StartTime { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        /// <summary>
        /// Total seats available for this showtime.
        /// Added so we can enforce capacity limits (BR-3 support).
        /// Default is 80 (8 rows × 10 seats).
        /// </summary>
        public int TotalSeats { get; set; } = 80;
        public int AvailableSeats { get; set; } = 80;

        // Gemini's original navigation properties
        public virtual Movie Movie { get; set; } = null!;
        public virtual Cinema Cinema { get; set; } = null!;

        // Navigation — one showtime can have many bookings
        public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}
