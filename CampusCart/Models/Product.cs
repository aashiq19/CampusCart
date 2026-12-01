using CampusCart.Enums;
using Microsoft.VisualBasic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class Product
{

    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "decimal(10, 2)")] // Clean currency mapping for MySQL
    [Range(0.01, 1000000.00)]
    public decimal Price { get; set; }

    [Required]
    public ProductCondition Condition { get; set; } = ProductCondition.Good;

    [Required]
    public ProductStatus Status { get; set; } = ProductStatus.Available;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // --- Foreign Keys ---

    // Matches IdentityUser.Id (string) from ASP.NET Core Identity
    [Required]
    public string SellerId { get; set; } = string.Empty;

    [ForeignKey(nameof(SellerId))]
    public ApplicationUser Seller { get; set; } = null!;

    [Required]
    public int CategoryId { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public Category Category { get; set; } = null!;

    // --- Navigation Properties (from your SRS Class Diagram) ---

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

    public ICollection<WishlistItem> WishlistItems { get; set; } = new List<WishlistItem>();

    public ICollection<PurchaseRequest> PurchaseRequests { get; set; } = new List<PurchaseRequest>();

    public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
}
