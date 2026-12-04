using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayrollWeb.Helpers;
using PayrollWeb.Services;

namespace PayrollWeb.Controllers;

[Authorize(Roles = "Admin,HR")]
public class PayrollController : Controller
{
    private readonly PayrollRunService _runs;
    private readonly AuditService _audit;
    public PayrollController(PayrollRunService runs, AuditService audit) { _runs = runs; _audit = audit; }

    public async Task<IActionResult> Index() => View(await _runs.GetRunsAsync());

    // Preview what a run would produce, then confirm with the POST below
    [HttpGet]
    public async Task<IActionResult> Run(int? year, int? month)
    {
        var now = PkTime.Now;
        var y = year is >= 2000 and <= 2100 ? year.Value : now.Year;
        var m = month is >= 1 and <= 12 ? month.Value : now.Month;
        ViewBag.ExistingId = await _runs.FindRunIdAsync(y, m);
        return View(await _runs.BuildAsync(y, m, User.Identity?.Name ?? ""));
    }

    [HttpPost]
    public async Task<IActionResult> Run(int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            TempData["Error"] = "Invalid month or year.";
            return RedirectToAction(nameof(Run));
        }
        try
        {
            var run = await _runs.RunAsync(year, month, User.Identity?.Name ?? "");
            await _audit.LogAsync(User.Identity?.Name, "Ran payroll", $"{run.Period} - {run.EmployeeCount} employees, net Rs. {run.TotalNet:N2}");
            TempData["Success"] = $"Payroll for {run.Period} completed.";
            return RedirectToAction(nameof(Details), new { id = run.Id });
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Run), new { year, month });
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var run = await _runs.GetAsync(id);
        if (run == null) return NotFound();
        return View(run);
    }

    public async Task<IActionResult> Export(int id)
    {
        var run = await _runs.GetAsync(id);
        if (run == null) return NotFound();
        var lines = new List<string> { Csv.Row("ID", "Name", "Department", "Type", "Absent Days", "Gross", "Absence Deduction", "Tax", "Loan Deduction", "Net") };
        foreach (var r in run.Records.OrderBy(r => r.EmployeeId))
            lines.Add(Csv.Row(r.EmployeeId, r.EmployeeName, r.Department, r.Type, r.AbsentDays, r.Gross, r.AbsenceDeduction, r.Tax, r.LoanDeduction, r.Net));
        lines.Add(Csv.Row("", "TOTAL", "", "", "", run.TotalGross, run.TotalAbsence, run.TotalTax, run.TotalLoan, run.TotalNet));
        return File(Csv.ToBytes(lines), "text/csv", $"payroll-{run.Year}-{run.Month:00}.csv");
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _runs.DeleteAsync(id))
        {
            await _audit.LogAsync(User.Identity?.Name, "Deleted payroll run", $"Run #{id}");
            TempData["Success"] = "Payroll run deleted.";
        }
        else TempData["Error"] = "Payroll run not found.";
        return RedirectToAction(nameof(Index));
    }
}
