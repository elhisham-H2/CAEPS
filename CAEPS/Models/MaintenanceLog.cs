using System.ComponentModel.DataAnnotations;

namespace CAEPS.Models;

public class MaintenanceLog
{
    public int Id { get; set; }

    [Required]
    public int AssetId { get; set; }
    public Asset? Asset { get; set; }

    [Required, StringLength(200)]
    public string IssueSummary { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ResolutionNotes { get; set; }

    public DateTime ReportedAt { get; set; } = DateTime.Now;

    public DateTime? CompletedAt { get; set; }

    public bool IsResolved => CompletedAt.HasValue;
}