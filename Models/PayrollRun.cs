using System.ComponentModel.DataAnnotations.Schema;

namespace PayrollWeb.Models;

public class PayrollRun
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "";
    public int EmployeeCount { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalAbsence { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalLoan { get; set; }
    public decimal TotalNet { get; set; }
    public List<PayrollRecord> Records { get; set; } = new();

    [NotMapped] public string Period => new DateTime(Year, Month, 1).ToString("MMMM yyyy");
}

public class PayrollRecord
{
    public int Id { get; set; }
    public int PayrollRunId { get; set; }
    public PayrollRun? Run { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Type { get; set; } = "";
    public int AbsentDays { get; set; }
    public decimal Gross { get; set; }
    public decimal AbsenceDeduction { get; set; }
    public decimal Tax { get; set; }
    public decimal LoanDeduction { get; set; }
    public decimal Net { get; set; }
}
