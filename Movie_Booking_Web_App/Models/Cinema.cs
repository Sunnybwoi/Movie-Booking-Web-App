using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Movie_Booking_Web_App.Models;
    public class Cinema
    {
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    /// <summary>Star rating out of 5. Added for display purposes.</summary>
    [Column(TypeName = "decimal(3,1)")]
    public decimal Rating { get; set; } = 4.5m;

    public int TotalScreens { get; set; } = 6;

    [MaxLength(600)]
    public string? ImageUrl { get; set; }

    // Navigation — Gemini's original relationship
    public virtual ICollection<Showtime> Showtimes { get; set; } = new List<Showtime>();
}

