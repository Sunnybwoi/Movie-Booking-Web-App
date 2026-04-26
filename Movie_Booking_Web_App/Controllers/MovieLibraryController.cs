using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Movie_Booking_Web_App.Data;
using Movie_Booking_Web_App.Models;
using Movie_Booking_Web_App.Services;

namespace Movie_Booking_Web_App.Controllers;

[Authorize]
// Code attribution:
// Code generation assisted by OpenAI ChatGPT (GPT-5 via Cursor), 2026.
public class MovieLibraryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IBlobServices _blobServices;
    private readonly IConfiguration _configuration;

    public MovieLibraryController(
        ApplicationDbContext context,
        IBlobServices blobServices,
        IConfiguration configuration)
    {
        _context = context;
        _blobServices = blobServices;
        _configuration = configuration;
    }

    public async Task<IActionResult> Index(string? searchTerm)
    {
        // Builds base query with cinema join so each movie card can display assigned cinema details.
        var query = _context.Movies
            .Include(m => m.Cinema)
            .OrderBy(m => m.Title)
            .AsQueryable();

        // Applies user-entered filtering for title/cinema search on the library page.
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim();
            query = query.Where(m =>
                m.Title.Contains(search) ||
                (m.Cinema != null && m.Cinema.Name.Contains(search)));
        }

        var movies = await query.ToListAsync();

        return View(new MovieLibraryIndexViewModel
        {
            Movies = movies,
            IsAdmin = User.IsInRole("Admin"),
            SearchTerm = searchTerm
        });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
        => View("Upsert", new MovieLibraryUpsertViewModel
        {
            Cinemas = await _context.Cinemas.OrderBy(c => c.Name).ToListAsync()
        });

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MovieLibraryUpsertViewModel vm, IFormFile? imageFile)
    {
        vm.Cinemas = await _context.Cinemas.OrderBy(c => c.Name).ToListAsync();
        if (!ModelState.IsValid) return View("Upsert", vm);

        // Maps validated form values into the Movie entity.
        var movie = new Movie
        {
            Title = vm.Title,
            DurationMinutes = vm.DurationMinutes,
            Year = vm.Year,
            CinemaId = vm.CinemaId
        };

        if (imageFile is not null && imageFile.Length > 0)
        {
            // Uploads movie poster to blob storage and stores the returned URL.
            var container = _configuration["BlobSettings:MovieImagesContainer"] ?? "movie-images";
            await using var stream = imageFile.OpenReadStream();
            movie.ImageUrl = await _blobServices.UploadImageBlobAsync(stream, imageFile.FileName, container);
        }

        _context.Movies.Add(movie);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Movie added to library.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _context.Movies.FindAsync(id);
        if (movie is null) return NotFound();

        return View("Upsert", new MovieLibraryUpsertViewModel
        {
            Id = movie.Id,
            Title = movie.Title,
            DurationMinutes = movie.DurationMinutes,
            Year = movie.Year,
            CinemaId = movie.CinemaId,
            ExistingImageUrl = movie.ImageUrl,
            Cinemas = await _context.Cinemas.OrderBy(c => c.Name).ToListAsync()
        });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MovieLibraryUpsertViewModel vm, IFormFile? imageFile)
    {
        if (vm.Id is null) return NotFound();
        var movie = await _context.Movies.FindAsync(vm.Id.Value);
        if (movie is null) return NotFound();

        vm.Cinemas = await _context.Cinemas.OrderBy(c => c.Name).ToListAsync();
        if (!ModelState.IsValid) return View("Upsert", vm);

        movie.Title = vm.Title;
        movie.DurationMinutes = vm.DurationMinutes;
        movie.Year = vm.Year;
        movie.CinemaId = vm.CinemaId;

        if (imageFile is not null && imageFile.Length > 0)
        {
            var container = _configuration["BlobSettings:MovieImagesContainer"] ?? "movie-images";
            await using var stream = imageFile.OpenReadStream();
            movie.ImageUrl = await _blobServices.UploadImageBlobAsync(stream, imageFile.FileName, container);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Movie library updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _context.Movies.FindAsync(id);
        if (movie is null) return NotFound();

        _context.Movies.Remove(movie);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Movie deleted from library.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Book(int id)
    {
        // Routes users into the booking flow only when cinema and future showtime are available.
        var movie = await _context.Movies.FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        if (movie.CinemaId is null)
        {
            TempData["Error"] = "This movie does not have a cinema assigned yet.";
            return RedirectToAction(nameof(Index));
        }

        var showtime = await _context.Showtimes
            .Where(s => s.MovieId == id && s.CinemaId == movie.CinemaId && s.StartTime > DateTime.Now)
            .OrderBy(s => s.StartTime)
            .FirstOrDefaultAsync();

        if (showtime is null)
        {
            TempData["Error"] = "No upcoming showtime exists for this movie at its assigned cinema.";
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction("Create", "Booking", new { showtimeId = showtime.Id });
    }
}
