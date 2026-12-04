namespace PayrollWeb.Models;

public enum AttendanceStatus { Present, Absent, Leave }

public class AttendanceRecord
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateOnly Date { get; set; }
    public AttendanceStatus Status { get; set; }
}
