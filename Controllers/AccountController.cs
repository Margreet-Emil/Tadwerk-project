using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<AppUser> _hasher;
    public AccountController(AppDbContext db, IPasswordHasher<AppUser> hasher) { _db = db; _hasher = hasher; }

    static string HomeFor(string role) => role switch
    {
        Roles.Admin => "Admin",
        Roles.Collector => "Collector",
        Roles.Business => "Business",
        Roles.Delivery => "Delivery",
        _ => "Customer"
    };

    [HttpGet] public IActionResult Login(string? returnUrl) { ViewBag.ReturnUrl = returnUrl; return View(); }

    [HttpPost]
    public async Task<IActionResult> Login(string? email, string? password, bool rememberMe, string? returnUrl)
    {
        var e = (email ?? "").Trim().ToLowerInvariant();
        var u = await _db.Users.FirstOrDefaultAsync(x => x.Email == e);
        if (u == null || _hasher.VerifyHashedPassword(u, u.PasswordHash, password ?? "") == PasswordVerificationResult.Failed)
        {
            ViewBag.Error = "Wrong email or password.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        await SignIn(u, rememberMe);
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && u.Role == Roles.Customer)
            return LocalRedirect(returnUrl);
        return RedirectToAction("Index", HomeFor(u.Role));
    }

    [HttpGet] public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(string? fullName, string? email, string? phone, string? address, string? password, string? confirmPassword, string? accountType)
    {
        var e = (email ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(e) || (password ?? "").Length < 6)
        {
            ViewBag.Error = "Fill every field. The password needs at least 6 characters.";
            return View();
        }
        if (confirmPassword != null && password != confirmPassword)
        {
            ViewBag.Error = "The password and confirmation password do not match.";
            return View();
        }
        if (await _db.Users.AnyAsync(x => x.Email == e))
        {
            ViewBag.Error = "This email is already registered.";
            return View();
        }
        var u = new AppUser
        {
            FullName = fullName.Trim(),
            Email = e,
            Phone = (phone ?? "").Trim(),
            Address = (address ?? "").Trim(),
            Role = accountType == "business" ? Roles.Business : Roles.Customer,
            IsCompany = accountType == "company"
        };
        u.PasswordHash = _hasher.HashPassword(u, password!);
        _db.Users.Add(u);
        await _db.SaveChangesAsync();
        await SignIn(u, false);
        if (u.Role == Roles.Customer && !u.HasDeliveryProfile)
        {
            TempData["ok"] = "Welcome to TADWEERK! Add your phone and address once, so ordering and pickups are quick.";
            return RedirectToAction("Profile", "Customer");
        }
        return RedirectToAction("Index", HomeFor(u.Role));
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    private async Task SignIn(AppUser u, bool rememberMe = false)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Name, u.FullName),
            new(ClaimTypes.Role, u.Role)
        };
        var id = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(id),
            new AuthenticationProperties { IsPersistent = rememberMe });
    }
}
