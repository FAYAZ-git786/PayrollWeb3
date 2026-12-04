using Microsoft.EntityFrameworkCore;
using PayrollWeb.Data;
using PayrollWeb.Models;
using PayrollWeb.ViewModels;

namespace PayrollWeb.Services;

public class PayrollService
{
    private readonly PayrollDbContext _db;
    public PayrollService(PayrollDbContext db) => _db = db;

    public async Task<List<Employee>> GetAllAsync(string? search, string? type)
    {
        IQueryable<Employee> q = _db.Employees.AsNoTracking();

        q = type switch
        {
            "FullTime" => q.OfType<FullTimeEmployee>(),
            "PartTime" => q.OfType<PartTimeEmployee>(),
            "Contract" => q.OfType<ContractEmployee>(),
            _ => q
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            var hasId = int.TryParse(s, out var idVal);
            q = q.Where(e => e.Name.ToLower().Contains(s)
                          || e.Department.ToLower().Contains(s)
                          || (hasId && e.Id == idVal));
        }
        return await q.OrderBy(e => e.Id).ToListAsync();
    }

    public Task<Employee?> GetAsync(int id)
        => _db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);

    public async Task<int> NextIdAsync()
        => (await _db.Employees.MaxAsync(e => (int?)e.Id) ?? 0) + 1;

    public async Task AddAsync(Employee e)
    {
        if (await _db.Employees.AnyAsync(x => x.Id == e.Id))
            throw new InvalidOperationException("An employee with this ID already exists.");
        _db.Employees.Add(e);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new InvalidOperationException("Could not save the employee. Please try again."); }
    }

    // Allows changing the employee type too, so the old row is replaced by the new one
    public async Task<bool> UpdateAsync(Employee updated)
    {
        var existing = await _db.Employees.FirstOrDefaultAsync(e => e.Id == updated.Id);
        if (existing == null) return false;
        updated.KeepCreatedAt(existing.CreatedAt);

        await using var tx = await _db.Database.BeginTransactionAsync();
        _db.Employees.Remove(existing);
        await _db.SaveChangesAsync();
        _db.Employees.Add(updated);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new InvalidOperationException("Could not update the employee. Please try again."); }
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> RemoveAsync(int id)
    {
        await _db.Users.Where(u => u.EmployeeId == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.EmployeeId, (int?)null));
        await _db.Attendances.Where(a => a.EmployeeId == id).ExecuteDeleteAsync();
        return await _db.Employees.Where(e => e.Id == id).ExecuteDeleteAsync() > 0;
    }

    public async Task<DashboardVM> GetDashboardAsync()
    {
        var all = await _db.Employees.AsNoTracking().ToListAsync();
        decimal gross = 0, tax = 0, net = 0;
        foreach (var e in all)
        {
            var g = e.CalculateGrossSalary();
            gross += g;
            tax += e.CalculateTax(g);
            net += e.CalculateNetSalary();
        }
        var runs = await _db.PayrollRuns.AsNoTracking()
            .OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).Take(6).ToListAsync();
        runs.Reverse();
        return new DashboardVM
        {
            Trend = runs.Select(r => new TrendPoint(r.Period, r.TotalNet)).ToList(),
            Total = all.Count,
            FullTime = all.Count(e => e is FullTimeEmployee),
            PartTime = all.Count(e => e is PartTimeEmployee),
            Contract = all.Count(e => e is ContractEmployee),
            Gross = gross, Tax = tax, Net = net,
            Departments = all.GroupBy(e => e.Department)
                .Select(g => new DepartmentStat(g.Key, g.Count(), g.Sum(e => e.CalculateNetSalary())))
                .OrderByDescending(d => d.Net).ToList(),
            Recent = all.OrderByDescending(e => e.CreatedAt).Take(5).ToList()
        };
    }
}
