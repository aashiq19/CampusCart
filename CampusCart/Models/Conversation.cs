using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class Conversation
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

    // Matches IdentityUser.Id (string)
    [Required]
    public string SellerId { get; set; } = string.Empty;

    [ForeignKey(nameof(SellerId))]
    public ApplicationUser Seller { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;

    // --- Navigation Properties ---
    public ICollection<Message> Messages { get; set; } = new List<Message>();

    public ICollection<Offer> Offers { get; set; } = new List<Offer>();
}
