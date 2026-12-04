using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayrollWeb.Helpers;
using PayrollWeb.Services;
using PayrollWeb.ViewModels;

namespace PayrollWeb.Controllers;

[Authorize(Roles = "Admin,HR")]
public class EmployeesController : Controller
{
    private readonly PayrollService _payroll;
    private readonly AuditService _audit;
    public EmployeesController(PayrollService payroll, AuditService audit) { _payroll = payroll; _audit = audit; }

    public async Task<IActionResult> Index() => View(await _payroll.GetAllAsync(null, null));

    public async Task<IActionResult> Export(string? q, string? type)
    {
        var list = await _payroll.GetAllAsync(q, type);
        var lines = new List<string> { Csv.Row("ID", "Name", "Department", "Type", "Gross", "Tax", "Loan Deduction", "Net Salary") };
        foreach (var e in list)
        {
            var g = e.CalculateGrossSalary(); var t = e.CalculateTax(g);
            lines.Add(Csv.Row(e.Id, e.Name, e.Department, e.Type, g, t, e.CalculateLoanDeduction(g - t), e.CalculateNetSalary()));
        }
        return File(Csv.ToBytes(lines), "text/csv", $"employees-{PkTime.Today:yyyy-MM-dd}.csv");
    }

    [HttpGet]
    public async Task<IActionResult> Create()
        => View(new EmployeeForm { Id = await _payroll.NextIdAsync() });

    [HttpPost]
    public async Task<IActionResult> Create(EmployeeForm f)
    {
        if (!ModelState.IsValid) return View(f);
        try
        {
            await _payroll.AddAsync(f.ToEmployee());
            await _audit.LogAsync(User.Identity?.Name, "Added employee", $"ID {f.Id} - {f.Name} ({f.Type})");
            TempData["Success"] = "Employee added successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError("", ex.Message);
            return View(f);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var e = await _payroll.GetAsync(id);
        if (e == null) return NotFound();
        return View(EmployeeForm.From(e));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, EmployeeForm f)
    {
        f.Id = id;
        if (!ModelState.IsValid) return View(f);
        try
        {
            if (!await _payroll.UpdateAsync(f.ToEmployee())) return NotFound();
            await _audit.LogAsync(User.Identity?.Name, "Updated employee", $"ID {id} - {f.Name}");
            TempData["Success"] = "Employee updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError("", ex.Message);
            return View(f);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _payroll.RemoveAsync(id))
        {
            await _audit.LogAsync(User.Identity?.Name, "Removed employee", $"ID {id}");
            TempData["Success"] = "Employee removed.";
        }
        else TempData["Error"] = "Employee not found.";
        return RedirectToAction(nameof(Index));
    }
}
