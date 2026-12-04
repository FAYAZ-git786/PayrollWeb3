using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollWeb.Data;
using PayrollWeb.Models;
using PayrollWeb.Services;
using PayrollWeb.ViewModels;

namespace PayrollWeb.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private static readonly string[] Roles = { "Admin", "HR", "Employee" };
    private readonly PayrollDbContext _db;
    private readonly AuditService _audit;
    public UsersController(PayrollDbContext db, AuditService audit) { _db = db; _audit = audit; }

    public async Task<IActionResult> Index()
    {
        ViewBag.Employees = await _db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Name);
        return View(await _db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Employees = await _db.Employees.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
        return View(new UserForm());
    }

    [HttpPost]
    public async Task<IActionResult> Create(UserForm f)
    {
        var name = f.Username.Trim().ToLowerInvariant();
        if (!Roles.Contains(f.Role)) ModelState.AddModelError(nameof(f.Role), "Invalid role.");
        if (await _db.Users.AnyAsync(u => u.Username == name)) ModelState.AddModelError(nameof(f.Username), "This username is already taken.");
        if (f.Role == "Employee")
        {
            if (f.EmployeeId == null || !await _db.Employees.AnyAsync(e => e.Id == f.EmployeeId))
                ModelState.AddModelError(nameof(f.EmployeeId), "Select the employee this login belongs to.");
        }
        else f.EmployeeId = null;

        if (!ModelState.IsValid)
        {
            ViewBag.Employees = await _db.Employees.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
            return View(f);
        }

        var user = new AppUser { Username = name, Role = f.Role, EmployeeId = f.EmployeeId };
        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, f.Password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(User.Identity?.Name, "Created user", $"{name} ({f.Role})");
        TempData["Success"] = $"User '{name}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) { TempData["Error"] = "User not found."; return RedirectToAction(nameof(Index)); }
        if (string.Equals(user.Username, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
        { TempData["Error"] = "You cannot delete your own account."; return RedirectToAction(nameof(Index)); }
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(User.Identity?.Name, "Deleted user", user.Username);
        TempData["Success"] = "User deleted.";
        return RedirectToAction(nameof(Index));
    }
}
