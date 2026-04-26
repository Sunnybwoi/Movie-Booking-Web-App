// ============================================================
// Program.cs
// Configures services, middleware, routing, Identity, EF Core,
// and auto-seeds the database on first run.
//
// Code attribution:
// Code generation assisted by OpenAI ChatGPT (GPT-5 via Cursor), 2026.
// ============================================================

using Movie_Booking_Web_App.Data;
using Movie_Booking_Web_App.Models;
using Movie_Booking_Web_App.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection; // <-- make AddDefaultIdentity extension methods visible


var builder = WebApplication.CreateBuilder(args);

// ── 1. EF Core — SQL Server ───────────────────────────────────
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── 2. ASP.NET Core Identity ──────────────────────────────────
// Replace AddDefaultIdentity with AddIdentity to avoid needing the UI package.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.SignIn.RequireConfirmedAccount = false;

    // Lockout after 5 bad attempts
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ── 3. MVC + Razor Pages ──────────────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(); // Required for Identity scaffold pages

// ── 4. Application Services ───────────────────────────────────
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<IBlobServices, BlobServices>();

// ── 5. Session ────────────────────────────────────────────────
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// ── 6. Middleware Pipeline ────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();  // Must be before UseAuthorization
app.UseAuthorization();
app.UseSession();

// ── 7. Seed the database on first run ─────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    db.Database.Migrate();
    DbSeeder.Seed(db);
    await IdentitySeeder.SeedAdminAsync(userManager, roleManager);
}

// ── 8. Routes ─────────────────────────────────────────────────
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // Identity pages live under /Identity/Account/*

app.Run();

/*
References (Harvard style)

Microsoft (2026) ASP.NET Core fundamentals. Available at:
https://learn.microsoft.com/aspnet/core/fundamentals/ (Accessed: 26 April 2026).

Microsoft (2026) Introduction to Razor Pages in ASP.NET Core. Available at:
https://learn.microsoft.com/aspnet/core/razor-pages/ (Accessed: 26 April 2026).

Microsoft (2026) EF Core migrations overview. Available at:
https://learn.microsoft.com/ef/core/managing-schemas/migrations/ (Accessed: 26 April 2026).

Microsoft (2026) Azure Blob Storage client library for .NET. Available at:
https://learn.microsoft.com/azure/storage/blobs/storage-blob-dotnet-get-started (Accessed: 26 April 2026).
*/
