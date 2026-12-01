using CampusCart.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class Report
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string ReporterId { get; set; } = string.Empty;

    [ForeignKey(nameof(ReporterId))]
    [InverseProperty(nameof(ApplicationUser.ReportsSubmitted))]
    public ApplicationUser Reporter { get; set; } = null!;

    // Optional when reporting a product listing directly
    public string? TargetUserId { get; set; }

    [ForeignKey(nameof(TargetUserId))]
    public ApplicationUser? TargetUser { get; set; }

    // Optional when reporting a user account directly
    public int? TargetProductId { get; set; }

    [ForeignKey(nameof(TargetProductId))]
    public Product? TargetProduct { get; set; }

    [Required]
    [StringLength(150)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(1500)]
    public string? Details { get; set; }

    // Stored under local storage (e.g., /images/reports/...)
    [StringLength(500)]
    public string? EvidenceImagePath { get; set; }

    [Required]
    public ReportStatus Status { get; set; } = ReportStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ResolvedAt { get; set; }

    public ICollection<ModerationLog> ModerationLogs { get; set; } = new List<ModerationLog>();
}
