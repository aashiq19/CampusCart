using CampusCart.Enums;

namespace CampusCart.DTOs.Products;

public class ProductCreateDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ProductCondition Condition { get; set; } = ProductCondition.Good;
    public int CategoryId { get; set; }
    public List<string> SavedImagePaths { get; set; } = new();
}
