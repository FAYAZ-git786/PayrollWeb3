using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayrollWeb.Services;

namespace PayrollWeb.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly PayrollService _payroll;
    public HomeController(PayrollService payroll) => _payroll = payroll;

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Employee")) return RedirectToAction("Show", "Payslip");
        return View(await _payroll.GetDashboardAsync());
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
