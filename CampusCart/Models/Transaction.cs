using CampusCart.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class Transaction
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int PurchaseRequestId { get; set; }

    [ForeignKey(nameof(PurchaseRequestId))]
    public PurchaseRequest PurchaseRequest { get; set; } = null!;

    [Required]
    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    // Matches IdentityUser.Id (string)
    [Required]
    public string BuyerId { get; set; } = string.Empty;

    [ForeignKey(nameof(BuyerId))]
    public ApplicationUser Buyer { get; set; } = null!;

    // Matches IdentityUser.Id (string)
    [Required]
    public string SellerId { get; set; } = string.Empty;

    [ForeignKey(nameof(SellerId))]
    public ApplicationUser Seller { get; set; } = null!;

    [Required]
    [Column(TypeName = "decimal(10, 2)")]
    [Range(0.01, 1000000.00)]
    public decimal FinalPrice { get; set; }

    [StringLength(250)]
    public string? HandoverLocation { get; set; } // e.g., Campus library, student center

    public DateTime? HandoverTime { get; set; }

    public bool IsSellerConfirmed { get; set; } = false;

    public bool IsBuyerConfirmed { get; set; } = false;

    [Required]
    public TransactionStatus Status { get; set; } = TransactionStatus.PendingHandover;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    [StringLength(500)]
    public string? CancellationReason { get; set; }
}
