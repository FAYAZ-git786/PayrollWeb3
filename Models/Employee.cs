using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PayrollWeb.Models;

public abstract class Employee
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Id { get; private set; }
    [MaxLength(100)] public string Name { get; private set; } = "";
    [MaxLength(60)] public string Department { get; private set; } = "";
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public decimal LoanDeduction { get; private set; }   // monthly loan / advance recovery

    protected Employee() { }

    protected Employee(int id, string name, string department)
    {
        if (id <= 0) throw new ArgumentException("Employee ID must be positive.");
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be empty.");
        if (string.IsNullOrWhiteSpace(department)) throw new ArgumentException("Department cannot be empty.");
        Id = id; Name = name.Trim(); Department = department.Trim();
    }

    public void KeepCreatedAt(DateTime value) => CreatedAt = value;

    public void SetLoanDeduction(decimal value)
    {
        if (value < 0) throw new ArgumentException("Loan deduction cannot be negative.");
        LoanDeduction = value;
    }

    [NotMapped] public abstract string Type { get; }
    public abstract decimal CalculateGrossSalary();

    // Default tax: 5% (same as the C++ base class)
    public virtual decimal CalculateTax(decimal gross) => gross * 0.05m;

    // Loan is recovered from the amount left after tax, never more than that amount
    public decimal CalculateLoanDeduction(decimal afterTax) => Math.Min(LoanDeduction, Math.Max(0m, afterTax));

    public decimal CalculateNetSalary()
    {
        var gross = CalculateGrossSalary();
        var afterTax = gross - CalculateTax(gross);
        return afterTax - CalculateLoanDeduction(afterTax);
    }
}

public class FullTimeEmployee : Employee
{
    public decimal BasicSalary { get; private set; }
    public decimal AllowancePercent { get; private set; }
    public decimal Bonus { get; private set; }

    private FullTimeEmployee() { }

    public FullTimeEmployee(int id, string name, string dept, decimal basic, decimal allowancePct, decimal bonus)
        : base(id, name, dept)
    {
        if (basic < 0 || allowancePct < 0 || bonus < 0)
            throw new ArgumentException("Salary values cannot be negative.");
        BasicSalary = basic; AllowancePercent = allowancePct; Bonus = bonus;
    }

    [NotMapped] public decimal Allowance => BasicSalary * AllowancePercent / 100m;
    public override decimal CalculateGrossSalary() => BasicSalary + Allowance + Bonus;

    public override decimal CalculateTax(decimal gross)
    {
        if (gross <= 50000m) return 0m;
        if (gross <= 100000m) return (gross - 50000m) * 0.05m;
        return 2500m + (gross - 100000m) * 0.10m;
    }
    [NotMapped] public override string Type => "Full-Time";
}

public class PartTimeEmployee : Employee
{
    public const decimal OvertimeAfter = 80m;
    public const decimal OvertimeRate = 1.5m;

    public decimal HourlyRate { get; private set; }
    public decimal HoursWorked { get; private set; }

    private PartTimeEmployee() { }

    public PartTimeEmployee(int id, string name, string dept, decimal rate, decimal hours)
        : base(id, name, dept)
    {
        if (rate < 0 || hours < 0) throw new ArgumentException("Rate and hours cannot be negative.");
        HourlyRate = rate; HoursWorked = hours;
    }

    [NotMapped] public decimal OvertimeHours => HoursWorked > OvertimeAfter ? HoursWorked - OvertimeAfter : 0m;
    [NotMapped] public decimal RegularPay => (HoursWorked - OvertimeHours) * HourlyRate;
    [NotMapped] public decimal OvertimePay => OvertimeHours * HourlyRate * OvertimeRate;
    public override decimal CalculateGrossSalary() => RegularPay + OvertimePay;
    [NotMapped] public override string Type => "Part-Time";
}

public class ContractEmployee : Employee
{
    public decimal ContractPayment { get; private set; }
    public decimal PerformanceBonus { get; private set; }

    private ContractEmployee() { }

    public ContractEmployee(int id, string name, string dept, decimal payment, decimal perfBonus)
        : base(id, name, dept)
    {
        if (payment < 0 || perfBonus < 0) throw new ArgumentException("Payment values cannot be negative.");
        ContractPayment = payment; PerformanceBonus = perfBonus;
    }

    public override decimal CalculateGrossSalary() => ContractPayment + PerformanceBonus;
    public override decimal CalculateTax(decimal gross) => gross * 0.10m;
    [NotMapped] public override string Type => "Contract";
}
