// ============================================================
    // Services/BookingService.cs
    // Encapsulates all booking business logic and rule enforcement.
    // Controllers call this service; they never query the DB directly.
    //
    // Business Rules:
    //   BR-1  One cinema at a time
    //   BR-2  One movie at a time
    //   BR-3  Multiple seats allowed
    //   BR-4  No double booking (seat-level)
    //   BR-5  At least 1 seat
    //   BR-6  Must be authenticated (enforced by [Authorize])
    //   BR-7  Cancellation releases seats
    //   BR-8  Cannot book past showtime
    // ============================================================

    using Movie_Booking_Web_App.Data;
    using Movie_Booking_Web_App.Models;
    using Microsoft.EntityFrameworkCore;

    namespace Movie_Booking_Web_App.Services;

public class BookingService
{
    private readonly ApplicationDbContext _db;

    public BookingService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ── Result wrapper ────────────────────────────────────────
    public record ServiceResult(bool Success, string? Error = null, Booking? Booking = null);

    // ─────────────────────────────────────────────────────────
    // CreateBookingAsync
    // Validates all 8 business rules then persists the booking.
    // Mirrors Gemini's BookingController.Create POST logic but
    // moves it to a dedicated service layer.
    // ─────────────────────────────────────────────────────────
    public async Task<ServiceResult> CreateBookingAsync(
        string userId,
        string customerEmail,
        int showtimeId,
        int seatCount)
    {
        // BR-5: At least 1 seat
        if (seatCount < 1)
            return new ServiceResult(false, "Please select at least 1 seat. (BR-5)");

        // BR-3: Gemini's max 10 seats per booking
        if (seatCount > 10)
            return new ServiceResult(false, "You cannot book more than 10 seats at once. (BR-3)");

        // Load showtime with cinema and movie details
        var showtime = await _db.Showtimes
            .Include(s => s.Movie)
            .Include(s => s.Cinema)
            .FirstOrDefaultAsync(s => s.Id == showtimeId);

        if (showtime is null)
            return new ServiceResult(false, "Showtime not found.");

        // BR-8: Cannot book a showtime that has already started
        if (DateTime.Now >= showtime.StartTime)
            return new ServiceResult(false,
                $"Bookings for '{showtime.Movie.Title}' are closed — showtime has passed. (BR-8)");

        // BR-4: Enough seats available
        if (showtime.AvailableSeats < seatCount)
            return new ServiceResult(false,
                $"Only {showtime.AvailableSeats} seat(s) remaining for this showtime. (BR-4)");

        // BR-1 & BR-2: User may only have ONE active booking at a time
        var existingActive = await _db.Bookings
            .Include(b => b.Showtime)
            .FirstOrDefaultAsync(b => b.UserId == userId && b.Status == BookingStatus.Active);

        if (existingActive is not null)
            return new ServiceResult(false,
                $"You already have an active booking for '{existingActive.Showtime.Movie?.Title ?? "a movie"}'. " +
                "Cancel it first to book again. (BR-1/BR-2)");

        // ── All rules passed — persist the booking ────────────
        using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var booking = new Booking
            {
                UserId = userId,
                CustomerEmail = customerEmail,
                ShowtimeId = showtimeId,
                SeatCount = seatCount,
                BookingDate = DateTime.Now,
                TotalPrice = seatCount * showtime.Price,
                Status = BookingStatus.Active,
            };

            _db.Bookings.Add(booking);

            // Reduce available seats (BR-4 enforcement)
            showtime.AvailableSeats -= seatCount;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new ServiceResult(true, Booking: booking);
        }
        catch
        {
            await tx.RollbackAsync();
            return new ServiceResult(false, "An error occurred saving your booking. Please try again.");
        }
    }

    // ─────────────────────────────────────────────────────────
    // CancelAsync (BR-7)
    // Cancels a booking and restores the seat count.
    // ─────────────────────────────────────────────────────────
    public async Task<ServiceResult> CancelAsync(int bookingId, string userId)
    {
        var booking = await _db.Bookings
            .Include(b => b.Showtime)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);

        if (booking is null)
            return new ServiceResult(false, "Booking not found.");

        if (booking.Status != BookingStatus.Active)
            return new ServiceResult(false, "Only active bookings can be cancelled.");

        // BR-8: Cannot cancel after showtime
        if (DateTime.Now >= booking.Showtime.StartTime)
            return new ServiceResult(false, "You cannot cancel after the showtime has passed.");

        // Restore seats (BR-7)
        booking.Showtime.AvailableSeats += booking.SeatCount;
        booking.Status = BookingStatus.Cancelled;

        await _db.SaveChangesAsync();
        return new ServiceResult(true);
    }

    // ─────────────────────────────────────────────────────────
    // GetUserBookingsAsync
    // Returns all bookings for the current user, newest first.
    // ─────────────────────────────────────────────────────────
    public async Task<List<Booking>> GetUserBookingsAsync(string userId)
    {
        return await _db.Bookings
            .Where(b => b.UserId == userId)
            .Include(b => b.Showtime)
                .ThenInclude(s => s.Movie)
            .Include(b => b.Showtime)
                .ThenInclude(s => s.Cinema)
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync();
    }

    // ─────────────────────────────────────────────────────────
    // HasActiveBookingAsync
    // Quick BR-1/BR-2 check.
    // ─────────────────────────────────────────────────────────
    public async Task<bool> HasActiveBookingAsync(string userId)
        => await _db.Bookings
               .AnyAsync(b => b.UserId == userId && b.Status == BookingStatus.Active);
}

