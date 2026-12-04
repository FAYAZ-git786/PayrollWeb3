using System.ComponentModel.DataAnnotations;

namespace PayrollWeb.ViewModels;

public class UserForm
{
    [Required, StringLength(50, MinimumLength = 3)] public string Username { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 6)] public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = "HR";
    public int? EmployeeId { get; set; }
}

public class AttendanceVM
{
    public DateOnly Date { get; set; }
    public List<PayrollWeb.Models.Employee> Employees { get; set; } = new();
    public Dictionary<int, PayrollWeb.Models.AttendanceStatus> Existing { get; set; } = new();
}
