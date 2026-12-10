using System.ComponentModel.DataAnnotations;

namespace CAEPS.Models;

public class CustodyLog
{
    public int Id { get; set; }

    [Required]
    public int AssetId { get; set; }
    public Asset? Asset { get; set; }

    [Required]
    public int UserAccountId { get; set; }
    public UserAccount? UserAccount { get; set; }

    public int? ReservationId { get; set; }
    public Reservation? Reservation { get; set; }

    public DateTime CheckedOutAt { get; set; } = DateTime.Now;

    public DateTime DueAt { get; set; }

    public DateTime? ReturnedAt { get; set; }

    [StringLength(250)]
    public string CheckoutCondition { get; set; } = "Good - Inspected";

    [StringLength(250)]
    public string? ReturnCondition { get; set; }

    public bool IsOverdue => ReturnedAt == null && DateTime.Now > DueAt;
}