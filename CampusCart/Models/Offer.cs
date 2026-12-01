using CampusCart.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class Offer
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int ConversationId { get; set; }

    [ForeignKey(nameof(ConversationId))]
    public Conversation Conversation { get; set; } = null!;

    // Matches IdentityUser.Id (string) for whoever proposed this offer/counteroffer
    [Required]
    public string ProposedByUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(ProposedByUserId))]
    public ApplicationUser ProposedByUser { get; set; } = null!;

    [Required]
    [Column(TypeName = "decimal(10, 2)")]
    [Range(0.01, 1000000.00)]
    public decimal OfferedPrice { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    [Required]
    public OfferStatus Status { get; set; } = OfferStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? RespondedAt { get; set; }
}
