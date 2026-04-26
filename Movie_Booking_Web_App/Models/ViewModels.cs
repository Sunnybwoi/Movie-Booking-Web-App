// ============================================================
// Models/ViewModels.cs
// Data-transfer objects passed from controllers to Razor views.
// ViewModels keep views decoupled from domain entities.
// ============================================================

using System.ComponentModel.DataAnnotations;

namespace Movie_Booking_Web_App.Models;

// ── Cinema list ───────────────────────────────────────────────
public class CinemaListViewModel
{
    public IEnumerable<Cinema> Cinemas { get; set; } = Enumerable.Empty<Cinema>();
    public bool IsAdmin { get; set; }
    public string? SearchTerm { get; set; }
}

// ── Movie list for a chosen cinema ───────────────────────────
public class MovieListViewModel
{
    public Cinema Cinema { get; set; } = null!;
    public IEnumerable<Movie> Movies { get; set; } = Enumerable.Empty<Movie>();
}

// ── Showtime list for a chosen movie at a cinema ─────────────
public class ShowtimeListViewModel
{
    public Movie Cinema { get; set; } = null!;
    public IEnumerable<Showtime> Showtimes { get; set; } = Enumerable.Empty<Showtime>();
}

// ── Booking Create (Gemini's original form, extended) ─────────
/// <summary>
/// Used by both GET and POST on BookingController.Create.
/// Keeps Gemini's CustomerEmail + SeatCount fields.
/// Adds pre-populated showtime detail for display.
/// </summary>
public class BookingCreateViewModel
{
    // Gemini's original fields
    public int ShowtimeId { get; set; }
    public Showtime? Showtime { get; set; }

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email.")]
    [Display(Name = "Your Email")]
    public string CustomerEmail { get; set; } = string.Empty;

    [Range(1, 10, ErrorMessage = "You can book between 1 and 10 seats.")]
    [Display(Name = "Number of Seats")]
    public int SeatCount { get; set; } = 1;

    // Added: show BR warning if user has an active booking
    public bool UserHasActiveBooking { get; set; }
    public string BlockMessage { get; set; } = string.Empty;
}

// ── Booking confirmation receipt ──────────────────────────────
public class BookingConfirmationViewModel
{
    public Booking Booking { get; set; } = null!;
}

// ── My Bookings list ──────────────────────────────────────────
public class MyBookingsViewModel
{
    public IEnumerable<Booking> Bookings { get; set; } = Enumerable.Empty<Booking>();
}

// ── Identity Register ─────────────────────────────────────────
public class RegisterViewModel
{
    [Required, MaxLength(100)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Passwords do not match.")]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class BookingHistoryViewModel
{
    public string? SearchTerm { get; set; }
    public IEnumerable<Booking> Bookings { get; set; } = Enumerable.Empty<Booking>();
}

public class MovieLibraryIndexViewModel
{
    public IEnumerable<Movie> Movies { get; set; } = Enumerable.Empty<Movie>();
    public bool IsAdmin { get; set; }
    public string? SearchTerm { get; set; }
}

public class MovieLibraryUpsertViewModel
{
    public int? Id { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, Range(1, 600)]
    public int DurationMinutes { get; set; }

    [Required, Range(1900, 2200)]
    public int Year { get; set; }

    public int? CinemaId { get; set; }
    public IEnumerable<Cinema> Cinemas { get; set; } = Enumerable.Empty<Cinema>();
    public string? ExistingImageUrl { get; set; }
}

public class CinemaUpsertViewModel
{
    public int? Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    [Range(0, 5)]
    public decimal Rating { get; set; } = 4.5m;

    [Range(1, 100)]
    public int TotalScreens { get; set; } = 6;

    public string? ExistingImageUrl { get; set; }
}

public class ShowtimeIndexViewModel
{
    public Cinema Cinema { get; set; } = null!;
    public IEnumerable<Showtime> Showtimes { get; set; } = Enumerable.Empty<Showtime>();
    public bool IsAdmin { get; set; }
}

public class ShowtimeUpsertViewModel
{
    public int? Id { get; set; }
    public int CinemaId { get; set; }

    [Required]
    public int MovieId { get; set; }

    [Required]
    public DateTime StartTime { get; set; } = DateTime.Now.AddDays(1);

    [Range(1, 10000)]
    public decimal Price { get; set; } = 100;

    [Range(1, 1000)]
    public int TotalSeats { get; set; } = 80;

    public IEnumerable<Movie> Movies { get; set; } = Enumerable.Empty<Movie>();
    public string CinemaName { get; set; } = string.Empty;
}
