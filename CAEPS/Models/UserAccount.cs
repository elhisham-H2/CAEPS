using System.ComponentModel.DataAnnotations;

namespace CAEPS.Models;

public enum UserRole
{
    Student,
    Faculty,
    LabStaff
}

public class UserAccount
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string CampusId { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Student;

    public bool HasAccountHold { get; set; } = false;

    public decimal UnpaidFees { get; set; } = 0m;

    public int MaxActiveLoans => Role == UserRole.Student ? 2 : 5;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<CustodyLog> CustodyLogs { get; set; } = new List<CustodyLog>();
}