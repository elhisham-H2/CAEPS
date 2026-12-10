using System.ComponentModel.DataAnnotations;

namespace CAEPS.Models;

public enum AssetStatus
{
    Available,
    Reserved,
    CheckedOut,
    UnderMaintenance
}

public class Asset
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string AssetTag { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Category { get; set; } = string.Empty;

    [StringLength(300)]
    public string Description { get; set; } = string.Empty;

    public AssetStatus Status { get; set; } = AssetStatus.Available;

    [Display(Name = "Daily Late Fee ($)")]
    public decimal DailyLateFee { get; set; } = 15.00m;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<CustodyLog> CustodyLogs { get; set; } = new List<CustodyLog>();
    public ICollection<MaintenanceLog> MaintenanceLogs { get; set; } = new List<MaintenanceLog>();
}