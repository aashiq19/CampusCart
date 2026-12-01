using System.ComponentModel.DataAnnotations;

namespace CampusCart.Models;

public class Category
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    // --- Navigation Properties ---
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
