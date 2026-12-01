using CampusCart.Enums;
using CampusCart.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace CampusCart.ViewModels;

public class ProductEditViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 1000000.00)]
    public decimal Price { get; set; }

    [Required]
    public ProductCondition Condition { get; set; }

    [Required(ErrorMessage = "Please select a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required]
    public ProductStatus Status { get; set; }

    public List<ProductImage> ExistingImages { get; set; } = new();

    public List<IFormFile>? NewImageFiles { get; set; }

    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();
}
