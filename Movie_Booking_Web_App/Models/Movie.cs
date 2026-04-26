using System.ComponentModel.DataAnnotations;

namespace Movie_Booking_Web_App.Models
{
    public class Movie
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Genre { get; set; } = string.Empty;

        public int DurationMinutes { get; set; }

        public int Year { get; set; }

        public int? CinemaId { get; set; }
        public Cinema? Cinema { get; set; }

        [MaxLength(600)]
        public string? ImageUrl { get; set; }

        // Navigation — a movie can be shown at many showtimes
        public virtual ICollection<Showtime> Showtimes { get; set; } = new List<Showtime>();
    }

}

