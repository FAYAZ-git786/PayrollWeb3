using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollWeb.Data;

namespace PayrollWeb.Controllers;

[Authorize(Roles = "Admin")]
public class AuditController : Controller
{
    private readonly PayrollDbContext _db;
    public AuditController(PayrollDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Id).Take(200).ToListAsync());
}
