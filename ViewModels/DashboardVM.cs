using PayrollWeb.Models;

namespace PayrollWeb.ViewModels;

public record DepartmentStat(string Department, int Count, decimal Net);
public record TrendPoint(string Label, decimal Net);

public class DashboardVM
{
    public int Total { get; set; }
    public int FullTime { get; set; }
    public int PartTime { get; set; }
    public int Contract { get; set; }
    public decimal Gross { get; set; }
    public decimal Tax { get; set; }
    public decimal Net { get; set; }
    public List<DepartmentStat> Departments { get; set; } = new();
    public List<Employee> Recent { get; set; } = new();
    public List<TrendPoint> Trend { get; set; } = new();
}
