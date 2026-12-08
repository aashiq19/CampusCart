using CampusCart.Enums;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(30)]
    public string? StudentId { get; set; } // Optional or null for Administrator accounts

    [StringLength(500)]
    public string? ProfileImageUrl { get; set; } // e.g., "/images/profiles/user123.jpg"

    [Required]
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;

    [Column(TypeName = "decimal(3, 2)")]
    public decimal AverageRating { get; set; } = 0.00m;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // --- Navigation Properties ---
    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<PurchaseRequest> PurchaseRequests { get; set; } = new List<PurchaseRequest>();
    public ICollection<Review> ReviewsWritten { get; set; } = new List<Review>();
    public ICollection<Review> ReviewsReceived { get; set; } = new List<Review>();
    public ICollection<Report> ReportsSubmitted { get; set; } = new List<Report>();

}
