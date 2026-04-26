// ============================================================
// Models/ApplicationUser.cs
// Extends ASP.NET Core Identity's IdentityUser with a display
// name. All auth (login / register / password) is handled by
// the Identity scaffold — we just add our custom property.
// ============================================================

    using Microsoft.AspNetCore.Identity;

    namespace Movie_Booking_Web_App.Models;

public class ApplicationUser : IdentityUser
{
    /// <summary>Customer's display name shown in the navbar.</summary>
    public string FullName { get; set; } = string.Empty;

    // Navigation — a user's booking history
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}