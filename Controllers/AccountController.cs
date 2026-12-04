using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollWeb.Data;
using PayrollWeb.Models;
using PayrollWeb.Services;

namespace PayrollWeb.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly PayrollDbContext _db;
    private readonly IConfiguration _cfg;
    private readonly AuditService _audit;
    public AccountController(PayrollDbContext db, IConfiguration cfg, AuditService audit)
    { _db = db; _cfg = cfg; _audit = audit; }

    private void Prepare(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        Prepare(returnUrl);
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl)
    {
        var name = (username ?? "").Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == name);
        var hasher = new PasswordHasher<AppUser>();

        if (user != null && hasher.VerifyHashedPassword(user, user.PasswordHash, password ?? "") != PasswordVerificationResult.Failed)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.Role)
            };
            if (user.EmployeeId != null) claims.Add(new Claim("EmployeeId", user.EmployeeId.Value.ToString()));
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
            await _audit.LogAsync(user.Username, "Signed in");
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }
        ViewBag.Error = "Invalid username or password.";
        Prepare(returnUrl);
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied() => View();
}
