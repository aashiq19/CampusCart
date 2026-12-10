using CampusCart.Enums;
using CampusCart.Models;

namespace CampusCart.ViewModels;

public class SellerSummaryViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
    public decimal AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public DateTime MemberSince { get; set; }
    public AccountStatus AccountStatus { get; set; }
    public int ActiveListings { get; set; }
    public int SoldCount { get; set; }
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public SellerSummaryViewModel Seller { get; set; } = null!;
    public List<Product> MoreFromSeller { get; set; } = new();
    public List<Product> RelatedProducts { get; set; } = new();
    public bool IsWishlisted { get; set; }
}

public class SellerProfileViewModel
{
    public SellerSummaryViewModel Seller { get; set; } = null!;
    public List<Product> Listings { get; set; } = new();
    public ProductStatus? StatusFilter { get; set; }
}