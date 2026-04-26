// ============================================================
// Controllers/HomeController.cs
// Handles the landing page and error page.
// ============================================================

using Microsoft.AspNetCore.Mvc;

namespace Movie_Booking_Web_App.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Cinema");

        return View();
    }

    public IActionResult Error() => View();
}
