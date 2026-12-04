using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayrollWeb.Services;

namespace PayrollWeb.Controllers;

[Authorize]
public class PayslipController : Controller
{
    private readonly PayrollService _payroll;
    private readonly PayrollRunService _runs;
    public PayslipController(PayrollService payroll, PayrollRunService runs) { _payroll = payroll; _runs = runs; }

    // Admin/HR can open any employee; an Employee user only ever sees their own
    public async Task<IActionResult> Show(int? id)
    {
        if (User.IsInRole("Employee"))
        {
            if (!int.TryParse(User.FindFirstValue("EmployeeId"), out var mine)) return View("NoLink");
            id = mine;
        }
        if (id == null) return NotFound();
        var e = await _payroll.GetAsync(id.Value);
        if (e == null) return User.IsInRole("Employee") ? View("NoLink") : NotFound();
        ViewBag.History = await _runs.GetHistoryForEmployeeAsync(e.Id);
        return View(e);
    }
}
