using PayrollWeb.Data;
using PayrollWeb.Models;

namespace PayrollWeb.Services;

public class AuditService
{
    private readonly PayrollDbContext _db;
    public AuditService(PayrollDbContext db) => _db = db;

    public async Task LogAsync(string? user, string action, string details = "")
    {
        _db.AuditLogs.Add(new AuditLog { Username = user ?? "system", Action = action, Details = details });
        await _db.SaveChangesAsync();
    }
}
