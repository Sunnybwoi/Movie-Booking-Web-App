using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Movie_Booking_Web_App.Models;
    public class Booking
    {
        public int Id { get; set; }

        // ── Gemini's original fields ──────────────────────────────

        /// <summary>
        /// Kept from Gemini. Also populated for logged-in users
        /// from their Identity email automatically.
        /// </summary>
        [Required, EmailAddress, MaxLength(200)]
        public string CustomerEmail { get; set; } = string.Empty;

        public int ShowtimeId { get; set; }

        /// <summary>Number of seats requested. (BR-3: multiple allowed)</summary>
        [Range(1, 10, ErrorMessage = "You can book between 1 and 10 seats.")]
        public int SeatCount { get; set; }

        public DateTime BookingDate { get; set; } = DateTime.Now;

        // Gemini's original navigation property
        public virtual Showtime Showtime { get; set; } = null!;

        // ── Added: Identity link ──────────────────────────────────
        /// <summary>
        /// Links booking to a logged-in user (nullable for guest support).
        /// Populated automatically from HttpContext in BookingService.
        /// </summary>
        public string? UserId { get; set; }
        public virtual ApplicationUser? User { get; set; }

        // ── Added: Status ─────────────────────────────────────────
        public BookingStatus Status { get; set; } = BookingStatus.Active;

        // ── Added: Total price snapshot ───────────────────────────
        [Column(TypeName = "decimal(10,2)")]
        public decimal TotalPrice { get; set; }
    }

    public enum BookingStatus
    {
        Active = 0,
        Cancelled = 1,
        Completed = 2
    }

