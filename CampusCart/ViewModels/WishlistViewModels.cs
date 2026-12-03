using CampusCart.Enums;

namespace CampusCart.ViewModels;

public class WishlistItemViewModel
{
    public int ProductId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ProductCondition Condition { get; set; }
    public ProductStatus Status { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public DateTime AddedAt { get; set; }
}

public class WishlistViewModel
{
    public List<WishlistItemViewModel> Items { get; set; } = new();
}

public class WishlistButtonViewModel
{
    public int ProductId { get; set; }
    public bool IsSaved { get; set; }
    public string? ReturnUrl { get; set; }
    public bool Compact { get; set; }
}