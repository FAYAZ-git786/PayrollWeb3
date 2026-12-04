using Microsoft.EntityFrameworkCore;
using PayrollWeb.Models;

namespace PayrollWeb.Data;

public class PayrollDbContext : DbContext
{
    public PayrollDbContext(DbContextOptions<PayrollDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayrollRecord> PayrollRecords => Set<PayrollRecord>();
    public DbSet<AttendanceRecord> Attendances => Set<AttendanceRecord>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder cb)
    {
        cb.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Employee>(b =>
        {
            b.ToTable("Employees");
            b.HasKey(e => e.Id);
            b.Property(e => e.Id).ValueGeneratedNever();
            b.HasIndex(e => e.Department);
            b.Ignore(e => e.Type);
            b.HasDiscriminator<string>("EmployeeType")
                .HasValue<FullTimeEmployee>("FullTime")
                .HasValue<PartTimeEmployee>("PartTime")
                .HasValue<ContractEmployee>("Contract");
        });
        mb.Entity<FullTimeEmployee>().Ignore(e => e.Allowance);
        mb.Entity<PartTimeEmployee>().Ignore(e => e.OvertimeHours).Ignore(e => e.RegularPay).Ignore(e => e.OvertimePay);

        mb.Entity<PayrollRun>(b =>
        {
            b.HasIndex(r => new { r.Year, r.Month }).IsUnique();
            b.Ignore(r => r.Period);
            b.HasMany(r => r.Records).WithOne(x => x.Run).HasForeignKey(x => x.PayrollRunId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<PayrollRecord>().HasIndex(r => r.EmployeeId);

        mb.Entity<AttendanceRecord>(b =>
        {
            b.Property(a => a.Status).HasConversion<string>().HasMaxLength(10);
            b.HasIndex(a => new { a.EmployeeId, a.Date }).IsUnique();
        });

        mb.Entity<AppUser>().HasIndex(u => u.Username).IsUnique();
    }
}
