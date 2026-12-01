using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class WishlistItem
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int WishlistId { get; set; }

    [ForeignKey(nameof(WishlistId))]
    public Wishlist Wishlist { get; set; } = null!;

    [Required]
    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
