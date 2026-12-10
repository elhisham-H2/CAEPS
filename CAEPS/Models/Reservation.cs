using System.ComponentModel.DataAnnotations;

namespace CAEPS.Models;

public enum ReservationStatus
{
    Confirmed,
    CheckedOut,
    Completed,
    Cancelled
}

public class Reservation
{
    public int Id { get; set; }

    [Required]
    public int AssetId { get; set; }
    public Asset? Asset { get; set; }

    [Required]
    public int UserAccountId { get; set; }
    public UserAccount? UserAccount { get; set; }

    [Required, Display(Name = "Start Date & Time")]
    public DateTime StartTime { get; set; }

    [Required, Display(Name = "End Date & Time")]
    public DateTime EndTime { get; set; }

    [StringLength(250)]
    public string Purpose { get; set; } = string.Empty;

    public ReservationStatus Status { get; set; } = ReservationStatus.Confirmed;
}