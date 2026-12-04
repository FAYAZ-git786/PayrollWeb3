using System.ComponentModel.DataAnnotations;
using PayrollWeb.Models;

namespace PayrollWeb.ViewModels;

public class EmployeeForm
{
    [Range(1, int.MaxValue, ErrorMessage = "ID must be a positive number.")]
    public int Id { get; set; }

    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(60)] public string Department { get; set; } = "";
    [Required] public string Type { get; set; } = "FullTime";   // FullTime | PartTime | Contract

    [Range(0, 1000000000)] public decimal BasicSalary { get; set; }
    [Range(0, 1000)] public decimal AllowancePercent { get; set; }
    [Range(0, 1000000000)] public decimal Bonus { get; set; }

    [Range(0, 1000000)] public decimal HourlyRate { get; set; }
    [Range(0, 744)] public decimal HoursWorked { get; set; }

    [Range(0, 1000000000)] public decimal ContractPayment { get; set; }
    [Range(0, 1000000000)] public decimal PerformanceBonus { get; set; }

    [Range(0, 1000000000)] public decimal LoanDeduction { get; set; }

    public Employee ToEmployee()
    {
        Employee e = Type switch
        {
            "PartTime" => new PartTimeEmployee(Id, Name, Department, HourlyRate, HoursWorked),
            "Contract" => new ContractEmployee(Id, Name, Department, ContractPayment, PerformanceBonus),
            _ => new FullTimeEmployee(Id, Name, Department, BasicSalary, AllowancePercent, Bonus)
        };
        e.SetLoanDeduction(LoanDeduction);
        return e;
    }

    public static EmployeeForm From(Employee e)
    {
        var f = new EmployeeForm { Id = e.Id, Name = e.Name, Department = e.Department, LoanDeduction = e.LoanDeduction };
        switch (e)
        {
            case FullTimeEmployee ft:
                f.Type = "FullTime"; f.BasicSalary = ft.BasicSalary;
                f.AllowancePercent = ft.AllowancePercent; f.Bonus = ft.Bonus; break;
            case PartTimeEmployee pt:
                f.Type = "PartTime"; f.HourlyRate = pt.HourlyRate; f.HoursWorked = pt.HoursWorked; break;
            case ContractEmployee ct:
                f.Type = "Contract"; f.ContractPayment = ct.ContractPayment; f.PerformanceBonus = ct.PerformanceBonus; break;
        }
        return f;
    }
}
