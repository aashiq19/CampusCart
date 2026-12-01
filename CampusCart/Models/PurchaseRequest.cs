using CampusCart.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class PurchaseRequest
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    // Matches IdentityUser.Id (string)
    [Required]
    public string BuyerId { get; set; } = string.Empty;

    [ForeignKey(nameof(BuyerId))]
    public ApplicationUser Buyer { get; set; } = null!;

    [Column(TypeName = "decimal(10, 2)")]
    [Range(0.01, 1000000.00)]
    public decimal? ProposedPrice { get; set; } // Optional agreed/offered price if different from listing price

    [StringLength(500)]
    public string? Message { get; set; }

    [Required]
    public PurchaseRequestStatus Status { get; set; } = PurchaseRequestStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? RespondedAt { get; set; }
}
