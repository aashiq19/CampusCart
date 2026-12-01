using CampusCart.Enums;

namespace CampusCart.DTOs.Products;

public class ProductFilterDto
{
    public string? SearchTerm { get; set; }
    public int? CategoryId { get; set; }
    public ProductCondition? Condition { get; set; }
    public ProductStatus? Status { get; set; } = ProductStatus.Available;
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? SellerId { get; set; }
    public bool IncludeUnavailableForOwner { get; set; } = false;
}
