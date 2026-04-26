// ============================================================
// Controllers/BookingController.cs
// Manages seat selection, booking creation, and cancellation.
//
// Route map:
//   GET  /Booking/SelectSeats/{movieId}   — Seat picker
//   POST /Booking/Create                  — Confirm booking
//   GET  /Booking/MyBookings              — Customer's bookings
//   POST /Booking/Cancel/{id}             — Cancel booking
//   GET  /Booking/Confirmation/{id}       — Receipt page
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Movie_Booking_Web_App.Data;
using Movie_Booking_Web_App.Models;
using Movie_Booking_Web_App.Services;

namespace CineBook.Controllers;

[Authorize] // BR-6: All booking actions require authentication
public class BookingController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly BookingService _bookingService;
    private readonly UserManager<ApplicationUser> _userManager;

    public BookingController(
        ApplicationDbContext context,
        BookingService bookingService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _bookingService = bookingService;
        _userManager = userManager;
    }

    // ──────────────────────────────────────────────────────────
    // GET: /Booking/Create?showtimeId=5
    // Gemini's original action — shows the booking form.
    // Extended: pre-populates CustomerEmail from Identity user,
    //           checks BR-1/BR-2 and shows a warning if blocked.
    // ──────────────────────────────────────────────────────────
    public async Task<IActionResult> Create(int showtimeId)
    {
        // Gemini's original showtime load with includes
        var showtime = await _context.Showtimes
            .Include(s => s.Movie)
            .Include(s => s.Cinema)
            .FirstOrDefaultAsync(s => s.Id == showtimeId);

        if (showtime is null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        var hasActiveBooking = await _bookingService.HasActiveBookingAsync(user!.Id);

        var vm = new BookingCreateViewModel
        {
            ShowtimeId = showtimeId,
            Showtime = showtime,
            CustomerEmail = user.Email ?? string.Empty, // pre-fill from Identity
            SeatCount = 1,
            UserHasActiveBooking = hasActiveBooking,
            BlockMessage = hasActiveBooking
                ? "You already have an active booking. Cancel it under My Bookings before booking again. (BR-1/BR-2)"
                : string.Empty,
        };

        return View(vm);
    }

    // ──────────────────────────────────────────────────────────
    // POST: /Booking/Create
    // Gemini's original POST action — saves the booking.
    // Extended: delegates validation to BookingService,
    //           auto-links to Identity UserId.
    // ──────────────────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingCreateViewModel vm)
    {
        // Re-load showtime for display if we return the view
        vm.Showtime = await _context.Showtimes
            .Include(s => s.Movie)
            .Include(s => s.Cinema)
            .FirstOrDefaultAsync(s => s.Id == vm.ShowtimeId);

        if (!ModelState.IsValid)
            return View(vm);

        var user = await _userManager.GetUserAsync(User);
        var result = await _bookingService.CreateBookingAsync(
            userId: user!.Id,
            customerEmail: vm.CustomerEmail,
            showtimeId: vm.ShowtimeId,
            seatCount: vm.SeatCount);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            vm.UserHasActiveBooking = true;
            vm.BlockMessage = result.Error!;
            return View(vm);
        }

        TempData["Success"] = "Your booking is confirmed! 🎉";
        return RedirectToAction(nameof(Confirmation), new { id = result.Booking!.Id });
    }

    // ──────────────────────────────────────────────────────────
    // GET: /Booking/Confirmation/{id}
    // Booking receipt page.
    // ──────────────────────────────────────────────────────────
    public async Task<IActionResult> Confirmation(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        var booking = await _context.Bookings
            .Include(b => b.Showtime)
                .ThenInclude(s => s.Movie)
            .Include(b => b.Showtime)
                .ThenInclude(s => s.Cinema)
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == user!.Id);

        if (booking is null) return NotFound();

        return View(new BookingConfirmationViewModel { Booking = booking });
    }

    // ──────────────────────────────────────────────────────────
    // GET: /Booking/MyBookings
    // Lists all bookings for the logged-in user.
    // ──────────────────────────────────────────────────────────
    public async Task<IActionResult> MyBookings()
    {
        var user = await _userManager.GetUserAsync(User);
        var bookings = await _bookingService.GetUserBookingsAsync(user!.Id);
        return View(new MyBookingsViewModel { Bookings = bookings });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> History(string? searchTerm)
    {
        var query = _context.Bookings
            .Include(b => b.Showtime)
                .ThenInclude(s => s.Movie)
            .Include(b => b.Showtime)
                .ThenInclude(s => s.Cinema)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim();
            var isBookingId = int.TryParse(search, out var bookingId);
            query = query.Where(b =>
                b.Showtime.Movie.Title.Contains(search) ||
                (isBookingId && b.Id == bookingId));
        }

        var bookings = await query
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync();

        return View(new BookingHistoryViewModel
        {
            SearchTerm = searchTerm,
            Bookings = bookings
        });
    }

    // ──────────────────────────────────────────────────────────
    // POST: /Booking/Cancel/{id}
    // Cancels a booking and releases seats. (BR-7)
    // ──────────────────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        var result = await _bookingService.CancelAsync(id, user!.Id);

        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Your booking has been cancelled and your seats have been released."
            : result.Error;

        return RedirectToAction(nameof(MyBookings));
    }
}
