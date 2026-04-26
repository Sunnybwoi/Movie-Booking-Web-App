// ============================================================
// Areas/Identity/Pages/Account/Login.cshtml.cs
// Handles sign-in using ASP.NET Core Identity.
// ============================================================

using System.ComponentModel.DataAnnotations;
using Movie_Booking_Web_App.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Movie_Booking_Web_App.Areas.Identity.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    public LoginModel(SignInManager<ApplicationUser> signInManager)
    {
        _signInManager = signInManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Username or email is required.")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl ?? Url.Content("~/");
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl ?? Url.Content("~/");

        if (!ModelState.IsValid) return Page();

        var username = Input.UsernameOrEmail.Trim();
        if (string.Equals(username, "admin", StringComparison.OrdinalIgnoreCase))
        {
            username = "admin";
            if (Input.Password != "admin123")
            {
                ModelState.AddModelError(string.Empty, "Invalid admin credentials.");
                return Page();
            }
        }

        var result = await _signInManager.PasswordSignInAsync(
            username,
            Input.Password,
            Input.RememberMe,
            lockoutOnFailure: true);  // Respects BR-6 lockout policy

        if (result.Succeeded)
            return LocalRedirect(ReturnUrl);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty,
                "Account locked due to too many failed attempts. Try again in 5 minutes.");
            return Page();
        }

        ModelState.AddModelError(string.Empty, "Invalid username/email or password.");
        return Page();
    }
}
