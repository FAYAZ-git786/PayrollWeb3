using Microsoft.EntityFrameworkCore;
using PayrollWeb.Data;
using PayrollWeb.Models;

namespace PayrollWeb.Services;

public class PayrollRunService
{
    private readonly PayrollDbContext _db;
    public PayrollRunService(PayrollDbContext db) => _db = db;

    public Task<List<PayrollRun>> GetRunsAsync()
        => _db.PayrollRuns.AsNoTracking().OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).ToListAsync();

    public Task<PayrollRun?> GetAsync(int id)
        => _db.PayrollRuns.AsNoTracking().Include(r => r.Records).FirstOrDefaultAsync(r => r.Id == id);

    public Task<int?> FindRunIdAsync(int year, int month)
        => _db.PayrollRuns.Where(r => r.Year == year && r.Month == month).Select(r => (int?)r.Id).FirstOrDefaultAsync();

    public Task<List<PayrollRecord>> GetHistoryForEmployeeAsync(int employeeId)
        => _db.PayrollRecords.AsNoTracking().Include(r => r.Run)
            .Where(r => r.EmployeeId == employeeId)
            .OrderByDescending(r => r.Run!.Year).ThenByDescending(r => r.Run!.Month).ToListAsync();

    // Calculates a payroll run without saving it (used for preview and for the real run)
    public async Task<PayrollRun> BuildAsync(int year, int month, string user)
    {
        var employees = await _db.Employees.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1);
        var absentList = await _db.Attendances.AsNoTracking()
            .Where(a => a.Date >= start && a.Date < end && a.Status == AttendanceStatus.Absent).ToListAsync();
        var absent = absentList.GroupBy(a => a.EmployeeId).ToDictionary(g => g.Key, g => g.Count());

        var run = new PayrollRun { Year = year, Month = month, CreatedBy = user, EmployeeCount = employees.Count };
        foreach (var e in employees)
        {
            var gross = e.CalculateGrossSalary();
            var days = absent.GetValueOrDefault(e.Id);
            // Full-time staff lose one day of pay (gross / 30) for each absent day
            var absDed = e is FullTimeEmployee ? Math.Min(Math.Round(gross / 30m * days, 2), gross) : 0m;
            var taxable = gross - absDed;
            var tax = e.CalculateTax(taxable);
            var afterTax = taxable - tax;
            var loan = e.CalculateLoanDeduction(afterTax);
            var net = afterTax - loan;

            run.Records.Add(new PayrollRecord
            {
                EmployeeId = e.Id, EmployeeName = e.Name, Department = e.Department, Type = e.Type,
                AbsentDays = days, Gross = gross, AbsenceDeduction = absDed, Tax = tax, LoanDeduction = loan, Net = net
            });
            run.TotalGross += gross; run.TotalAbsence += absDed; run.TotalTax += tax; run.TotalLoan += loan; run.TotalNet += net;
        }
        return run;
    }

    public async Task<PayrollRun> RunAsync(int year, int month, string user)
    {
        if (await FindRunIdAsync(year, month) != null)
            throw new InvalidOperationException("Payroll for this month has already been run.");
        var run = await BuildAsync(year, month, user);
        if (run.EmployeeCount == 0) throw new InvalidOperationException("There are no employees to process.");
        _db.PayrollRuns.Add(run);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new InvalidOperationException("Could not save the payroll run. It may already exist."); }
        return run;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await _db.PayrollRecords.Where(r => r.PayrollRunId == id).ExecuteDeleteAsync();
        return await _db.PayrollRuns.Where(r => r.Id == id).ExecuteDeleteAsync() > 0;
    }
}
