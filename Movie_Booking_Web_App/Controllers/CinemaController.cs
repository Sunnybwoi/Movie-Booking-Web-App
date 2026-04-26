// ============================================================
// Controllers/CinemaController.cs
// Displays the list of available cinemas.
// Requires the user to be logged in before browsing. (BR-6)
// ============================================================

using Movie_Booking_Web_App.Data;
using Movie_Booking_Web_App.Models;
using Movie_Booking_Web_App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Movie_Booking_Web_App.Controllers;

[Authorize] // BR-6
// Code attribution:
// Code generation assisted by OpenAI ChatGPT (GPT-5 via Cursor), 2026.
public class CinemaController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IBlobServices _blobServices;
    private readonly IConfiguration _configuration;

    public CinemaController(ApplicationDbContext context, IBlobServices blobServices, IConfiguration configuration)
    {
        _context = context;
        _blobServices = blobServices;
        _configuration = configuration;
    }

    // GET /Cinema
    public async Task<IActionResult> Index(string? searchTerm)
    {
        // Loads cinema cards with showtime counts for the index page.
        var query = _context.Cinemas
            .Include(c => c.Showtimes)
            .OrderBy(c => c.Name)
            .AsQueryable();

        // Applies search by cinema name or location from the page search bar.
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim();
            query = query.Where(c =>
                c.Name.Contains(search) ||
                c.Location.Contains(search));
        }

        var cinemas = await query.ToListAsync();

        return View(new CinemaListViewModel
        {
            Cinemas = cinemas,
            IsAdmin = User.IsInRole("Admin"),
            SearchTerm = searchTerm
        });
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
        => View("Upsert", new CinemaUpsertViewModel());

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CinemaUpsertViewModel vm, IFormFile? imageFile)
    {
        if (!ModelState.IsValid) return View("Upsert", vm);

        // Creates cinema entity from form data.
        var cinema = new Cinema
        {
            Name = vm.Name,
            Location = vm.Location,
            Rating = vm.Rating,
            TotalScreens = vm.TotalScreens
        };

        if (imageFile is not null && imageFile.Length > 0)
        {
            // Stores cinema image in blob storage and saves URL for rendering on cards.
            var container = _configuration["BlobSettings:CinemaImagesContainer"] ?? "cinema-images";
            await using var stream = imageFile.OpenReadStream();
            cinema.ImageUrl = await _blobServices.UploadImageBlobAsync(stream, imageFile.FileName, container);
        }

        _context.Cinemas.Add(cinema);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Cinema added.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var cinema = await _context.Cinemas.FindAsync(id);
        if (cinema is null) return NotFound();

        return View("Upsert", new CinemaUpsertViewModel
        {
            Id = cinema.Id,
            Name = cinema.Name,
            Location = cinema.Location,
            Rating = cinema.Rating,
            TotalScreens = cinema.TotalScreens,
            ExistingImageUrl = cinema.ImageUrl
        });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CinemaUpsertViewModel vm, IFormFile? imageFile)
    {
        if (vm.Id is null) return NotFound();
        var cinema = await _context.Cinemas.FindAsync(vm.Id.Value);
        if (cinema is null) return NotFound();
        if (!ModelState.IsValid) return View("Upsert", vm);

        cinema.Name = vm.Name;
        cinema.Location = vm.Location;
        cinema.Rating = vm.Rating;
        cinema.TotalScreens = vm.TotalScreens;

        if (imageFile is not null && imageFile.Length > 0)
        {
            var container = _configuration["BlobSettings:CinemaImagesContainer"] ?? "cinema-images";
            await using var stream = imageFile.OpenReadStream();
            cinema.ImageUrl = await _blobServices.UploadImageBlobAsync(stream, imageFile.FileName, container);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Cinema updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var cinema = await _context.Cinemas.FindAsync(id);
        if (cinema is null) return NotFound();

        _context.Cinemas.Remove(cinema);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Cinema deleted.";
        return RedirectToAction(nameof(Index));
    }
}
