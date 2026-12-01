using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusCart.Models;

public class Review
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int TransactionId { get; set; }

    [ForeignKey(nameof(TransactionId))]
    public Transaction Transaction { get; set; } = null!;

    // Buyer writing the review
    [Required]
    public string ReviewerId { get; set; } = string.Empty;

    [ForeignKey(nameof(ReviewerId))]
    [InverseProperty(nameof(ApplicationUser.ReviewsWritten))]
    public ApplicationUser Reviewer { get; set; } = null!;

    // Seller receiving the review
    [Required]
    public string SellerId { get; set; } = string.Empty;

    [ForeignKey(nameof(SellerId))]
    [InverseProperty(nameof(ApplicationUser.ReviewsReceived))]
    public ApplicationUser Seller { get; set; } = null!;

    [Required]
    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(1000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
