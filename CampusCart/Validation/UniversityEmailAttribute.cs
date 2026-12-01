using System.ComponentModel.DataAnnotations;

namespace CampusCart.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
public class UniversityEmailAttribute : ValidationAttribute
{
    private readonly string[] _allowedDomains;

    public UniversityEmailAttribute(params string[] allowedDomains)
    {
        _allowedDomains = allowedDomains.Length > 0
            ? allowedDomains
            : new[] { "g.bracu.ac.bd" };

        ErrorMessage = $"Please use a valid university email address ({string.Join(", ", _allowedDomains.Select(d => $"@{d}"))}).";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string email || string.IsNullOrWhiteSpace(email))
        {
            // Let [Required] handle empty values
            return ValidationResult.Success;
        }

        string trimmed = email.Trim();
        int atIndex = trimmed.LastIndexOf('@');
        if (atIndex <= 0 || atIndex == trimmed.Length - 1)
        {
            return new ValidationResult(ErrorMessage);
        }

        string domain = trimmed[(atIndex + 1)..];
        bool isAllowed = _allowedDomains.Any(d =>
            string.Equals(domain, d.TrimStart('@'), StringComparison.OrdinalIgnoreCase));

        return isAllowed
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage);
    }
}
