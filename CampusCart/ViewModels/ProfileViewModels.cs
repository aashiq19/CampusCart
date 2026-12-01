using CampusCart.Enums;
using System.ComponentModel.DataAnnotations;

namespace CampusCart.ViewModels;

public class ProfileViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? ProfileImageUrl { get; set; }
    public AccountStatus AccountStatus { get; set; }
    public decimal AverageRating { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ProfileEditViewModel
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Student ID")]
    public string StudentId { get; set; } = string.Empty;

    [Display(Name = "University Email")]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [StringLength(25)]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    public string? CurrentProfileImageUrl { get; set; }

    [Display(Name = "New Profile Photo")]
    public IFormFile? ProfileImageFile { get; set; }

    [Display(Name = "Remove current photo")]
    public bool RemoveProfileImage { get; set; }
}