using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Movie_Booking_Web_App.Data;
using Movie_Booking_Web_App.Models;

namespace Movie_Booking_Web_App.Controllers
{
    [Authorize] // BR-6
    // Code attribution:
    // Code generation assisted by OpenAI ChatGPT (GPT-5 via Cursor), 2026.
    public class ShowtimeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShowtimeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET /Showtime/Index/5   (cinemaId)
        // Lists all upcoming showtimes at the chosen cinema
        public async Task<IActionResult> Index(int id) // id = cinemaId
        {
            // Fetches upcoming showtimes for the selected cinema.
            var cinema = await _context.Cinemas.FindAsync(id);
            if (cinema is null) return NotFound();

            var showtimes = await _context.Showtimes
                .Where(s => s.CinemaId == id && s.StartTime > DateTime.Now)
                .Include(s => s.Movie)
                .Include(s => s.Cinema)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            return View(new ShowtimeIndexViewModel
            {
                Cinema = cinema,
                Showtimes = showtimes,
                IsAdmin = User.IsInRole("Admin")
            });
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(int cinemaId)
        {
            var cinema = await _context.Cinemas.FindAsync(cinemaId);
            if (cinema is null) return NotFound();

            var movies = await _context.Movies.OrderBy(m => m.Title).ToListAsync();
            return View("Upsert", new ShowtimeUpsertViewModel
            {
                CinemaId = cinemaId,
                CinemaName = cinema.Name,
                Movies = movies
            });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ShowtimeUpsertViewModel vm)
        {
            vm.Movies = await _context.Movies.OrderBy(m => m.Title).ToListAsync();
            vm.CinemaName = (await _context.Cinemas.FindAsync(vm.CinemaId))?.Name ?? "Cinema";
            if (!ModelState.IsValid) return View("Upsert", vm);

            // Initializes available seats to total seats on first creation.
            var showtime = new Showtime
            {
                CinemaId = vm.CinemaId,
                MovieId = vm.MovieId,
                StartTime = vm.StartTime,
                Price = vm.Price,
                TotalSeats = vm.TotalSeats,
                AvailableSeats = vm.TotalSeats
            };

            _context.Showtimes.Add(showtime);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Showtime added.";
            return RedirectToAction(nameof(Index), new { id = vm.CinemaId });
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var showtime = await _context.Showtimes
                .Include(s => s.Cinema)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (showtime is null) return NotFound();

            var movies = await _context.Movies.OrderBy(m => m.Title).ToListAsync();
            return View("Upsert", new ShowtimeUpsertViewModel
            {
                Id = showtime.Id,
                CinemaId = showtime.CinemaId,
                MovieId = showtime.MovieId,
                StartTime = showtime.StartTime,
                Price = showtime.Price,
                TotalSeats = showtime.TotalSeats,
                CinemaName = showtime.Cinema.Name,
                Movies = movies
            });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ShowtimeUpsertViewModel vm)
        {
            if (vm.Id is null) return NotFound();
            var showtime = await _context.Showtimes.FindAsync(vm.Id.Value);
            if (showtime is null) return NotFound();

            vm.Movies = await _context.Movies.OrderBy(m => m.Title).ToListAsync();
            vm.CinemaName = (await _context.Cinemas.FindAsync(vm.CinemaId))?.Name ?? "Cinema";
            if (!ModelState.IsValid) return View("Upsert", vm);

            // Preserves already booked seats when total capacity is changed.
            var bookedSeats = showtime.TotalSeats - showtime.AvailableSeats;
            if (vm.TotalSeats < bookedSeats)
            {
                ModelState.AddModelError(nameof(vm.TotalSeats), $"Total seats cannot be less than already booked seats ({bookedSeats}).");
                return View("Upsert", vm);
            }

            showtime.MovieId = vm.MovieId;
            showtime.StartTime = vm.StartTime;
            showtime.Price = vm.Price;
            showtime.TotalSeats = vm.TotalSeats;
            showtime.AvailableSeats = vm.TotalSeats - bookedSeats;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Showtime updated.";
            return RedirectToAction(nameof(Index), new { id = vm.CinemaId });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int cinemaId)
        {
            var showtime = await _context.Showtimes.FindAsync(id);
            if (showtime is null) return NotFound();

            // Prevents deletion if bookings already exist to protect booking history integrity.
            var hasBookings = await _context.Bookings.AnyAsync(b => b.ShowtimeId == id);
            if (hasBookings)
            {
                TempData["Error"] = "Cannot delete a showtime that already has bookings.";
                return RedirectToAction(nameof(Index), new { id = cinemaId });
            }

            _context.Showtimes.Remove(showtime);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Showtime deleted.";
            return RedirectToAction(nameof(Index), new { id = cinemaId });
        }
    }
}
