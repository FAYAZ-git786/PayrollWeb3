using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollWeb.Data;
using PayrollWeb.Helpers;
using PayrollWeb.Models;
using PayrollWeb.Services;
using PayrollWeb.ViewModels;

namespace PayrollWeb.Controllers;

[Authorize(Roles = "Admin,HR")]
public class AttendanceController : Controller
{
    private readonly PayrollDbContext _db;
    private readonly AuditService _audit;
    public AttendanceController(PayrollDbContext db, AuditService audit) { _db = db; _audit = audit; }

    public async Task<IActionResult> Index(DateOnly? date)
    {
        var d = date ?? PkTime.Today;
        var vm = new AttendanceVM
        {
            Date = d,
            Employees = await _db.Employees.AsNoTracking().OrderBy(e => e.Id).ToListAsync(),
            Existing = (await _db.Attendances.AsNoTracking().Where(a => a.Date == d).ToListAsync())
                .ToDictionary(a => a.EmployeeId, a => a.Status)
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Save(DateOnly date, Dictionary<int, string>? status)
    {
        if (date == default) date = PkTime.Today;
        status ??= new Dictionary<int, string>();
        var existing = await _db.Attendances.Where(a => a.Date == date).ToListAsync();
        var validIds = await _db.Employees.Select(e => e.Id).ToListAsync();
        foreach (var (empId, value) in status)
        {
            if (!validIds.Contains(empId) || !Enum.TryParse<AttendanceStatus>(value, out var st)) continue;
            var rec = existing.FirstOrDefault(a => a.EmployeeId == empId);
            if (rec == null) _db.Attendances.Add(new AttendanceRecord { EmployeeId = empId, Date = date, Status = st });
            else rec.Status = st;
        }
        await _db.SaveChangesAsync();
        await _audit.LogAsync(User.Identity?.Name, "Saved attendance", date.ToString("yyyy-MM-dd"));
        TempData["Success"] = $"Attendance saved for {date:dd MMM yyyy}.";
        return RedirectToAction(nameof(Index), new { date = date.ToString("yyyy-MM-dd") });
    }

    public async Task<IActionResult> Summary(int? year, int? month)
    {
        var now = PkTime.Now;
        var y = year is >= 2000 and <= 2100 ? year.Value : now.Year;
        var m = month is >= 1 and <= 12 ? month.Value : now.Month;
        var start = new DateOnly(y, m, 1);
        var end = start.AddMonths(1);
        ViewBag.Year = y; ViewBag.Month = m;
        ViewBag.Employees = await _db.Employees.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
        var records = await _db.Attendances.AsNoTracking().Where(a => a.Date >= start && a.Date < end).ToListAsync();
        return View(records);
    }
}
