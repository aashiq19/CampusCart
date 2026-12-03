using System.ComponentModel.DataAnnotations;

namespace CampusCart.ViewModels;

public class CreatePurchaseRequestViewModel
{
    [Required]
    public int ProductId { get; set; }

    public string ProductTitle { get; set; } = string.Empty;
    public decimal ProductPrice { get; set; }
    public string SellerName { get; set; } = string.Empty;

    [Range(0.01, 1000000.00, ErrorMessage = "Proposed price must be greater than 0.")]
    [Display(Name = "Proposed Price (Optional)")]
    public decimal? ProposedPrice { get; set; }

    [StringLength(500, ErrorMessage = "Message cannot exceed 500 characters.")]
    [Display(Name = "Message to Seller (Optional)")]
    public string? Message { get; set; }
}
