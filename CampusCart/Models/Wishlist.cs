using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class Wishlist
{
    [Key]
    public int Id { get; set; }

    // Matches IdentityUser.Id (string) from ASP.NET Core Identity
    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser User { get; set; } = null!;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property to all saved items in this wishlist
    public ICollection<WishlistItem> Items { get; set; } = new List<WishlistItem>();
}
