using CampusCart.Enums;

namespace CampusCart.DTOs.Products;

public class ProductUpdateDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ProductCondition Condition { get; set; }
    public int CategoryId { get; set; }
    public ProductStatus Status { get; set; }
    public List<string> NewImagePaths { get; set; } = new();
}
