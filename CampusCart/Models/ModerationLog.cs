using CampusCart.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class ModerationLog
{
    [Key]
    public int Id { get; set; }

    // Matches IdentityUser.Id (string) for the Admin executing the action
    [Required]
    public string AdminId { get; set; } = string.Empty;

    [ForeignKey(nameof(AdminId))]
    public ApplicationUser Admin { get; set; } = null!;

    // Optional when an admin takes direct action outside a report
    public int? ReportId { get; set; }

    [ForeignKey(nameof(ReportId))]
    public Report? Report { get; set; }

    // Optional when action targets a specific user
    public string? TargetUserId { get; set; }

    [ForeignKey(nameof(TargetUserId))]
    public ApplicationUser? TargetUser { get; set; }

    // Optional when action targets a specific product listing
    public int? TargetProductId { get; set; }

    [ForeignKey(nameof(TargetProductId))]
    public Product? TargetProduct { get; set; }

    [Required]
    public ModerationActionType ActionTaken { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime ActionDate { get; set; } = DateTime.UtcNow;
}
