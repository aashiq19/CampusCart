using CampusCart.Data;
using CampusCart.Enums;
using CampusCart.Models;
using CampusCart.ServiceContracts;
using CampusCart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCart.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IConfiguration _configuration;
    private readonly IFileStorageService _fileStorage;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        RoleManager<IdentityRole> roleManager, IConfiguration configuration, IFileStorageService fileStorageService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
        _configuration = configuration;
        _fileStorage = fileStorageService;
    }
    private bool IsAllowedUniversityEmail(string email)
    {
        int atIndex = email.LastIndexOf('@');
        if (atIndex <= 0 || atIndex == email.Length - 1)
        {
            return false;
        }

        string domain = email[(atIndex + 1)..];
        var allowedDomains = _configuration
            .GetSection("UniversityAuth:AllowedDomains")
            .Get<string[]>() ?? new[] { "g.bracu.ac.bd" };

        return allowedDomains.Any(d =>
            string.Equals(domain, d.TrimStart('@'), StringComparison.OrdinalIgnoreCase));
    }

    // GET: /Account/Register
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Products");
        }

        return View(new RegisterViewModel());
    }


    // POST: /Account/Register
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        string normalizedEmail = vm.Email.Trim();
        if (!IsAllowedUniversityEmail(normalizedEmail))
        {
            ModelState.AddModelError(
                nameof(vm.Email),
                "Registration is restricted to official @g.bracu.ac.bd email addresses.");
            return View(vm);
        }

        string normalizedStudentId = vm.StudentId.Trim();
        bool studentIdTaken = await EntityFrameworkQueryableExtensions.AnyAsync(
            _userManager.Users,
            u => u.StudentId == normalizedStudentId);

        if (studentIdTaken)
        {
            ModelState.AddModelError(nameof(vm.StudentId), "This Student ID is already registered.");
            return View(vm);
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = vm.FullName.Trim(),
            StudentId = normalizedStudentId,
            PhoneNumber = string.IsNullOrWhiteSpace(vm.PhoneNumber) ? null : vm.PhoneNumber.Trim(),
            AccountStatus = AccountStatus.Active,
            EmailConfirmed = true, // Flip to false once SMTP confirmation flow is wired
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, vm.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(vm);
        }

        if (!await _roleManager.RoleExistsAsync(AppRoles.Student))
        {
            await _roleManager.CreateAsync(new IdentityRole(AppRoles.Student));
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Student);
        await _signInManager.SignInAsync(user, isPersistent: false);

        TempData["SuccessMessage"] = $"Welcome to CampusCart, {user.FullName}!";
        return RedirectToAction("Index", "Products");
    }


    // GET: /Account/Login
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Products");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // POST: /Account/Login
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        var user = await _userManager.FindByEmailAsync(vm.Email.Trim());
        if (user is not null && user.AccountStatus == AccountStatus.Suspended)
        {
            ModelState.AddModelError(string.Empty, "Your account has been suspended. Contact an administrator.");
            return View(vm);
        }

        var result = await _signInManager.PasswordSignInAsync(
            vm.Email.Trim(),
            vm.Password,
            vm.RememberMe,
            lockoutOnFailure: false);

        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
            {
                return Redirect(vm.ReturnUrl);
            }

            return RedirectToAction("Index", "Products");
        }

        if (result.IsNotAllowed)
        {
            ModelState.AddModelError(string.Empty, "Email confirmation is required before signing in.");
            return View(vm);
        }

        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(vm);
    }

    // POST: /Account/Logout
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Products");
    }

    // GET: /Account/AccessDenied
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // GET: /Account/Profile
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var vm = new ProfileViewModel
        {
            FullName = user.FullName,
            StudentId = user.StudentId,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            ProfileImageUrl = user.ProfileImageUrl,
            AccountStatus = user.AccountStatus,
            AverageRating = user.AverageRating,
            CreatedAt = user.CreatedAt
        };

        return View(vm);
    }

    // GET: /Account/EditProfile
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> EditProfile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var vm = new ProfileEditViewModel
        {
            FullName = user.FullName,
            StudentId = user.StudentId,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            CurrentProfileImageUrl = user.ProfileImageUrl
        };

        return View(vm);
    }

    // POST: /Account/EditProfile
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(ProfileEditViewModel vm)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        // Keep read-only fields accurate if re-rendering on validation failure
        vm.StudentId = user.StudentId;
        vm.Email = user.Email ?? string.Empty;
        vm.CurrentProfileImageUrl = user.ProfileImageUrl;

        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        string? oldImagePath = user.ProfileImageUrl;
        string? newImagePath = null;

        if (vm.ProfileImageFile is not null && vm.ProfileImageFile.Length > 0)
        {
            var uploadResult = await _fileStorage.SaveProfileImageAsync(vm.ProfileImageFile);
            if (!uploadResult.Success || uploadResult.SavedPaths.Count == 0)
            {
                ModelState.AddModelError(
                    nameof(vm.ProfileImageFile),
                    uploadResult.Error ?? "Could not upload profile photo.");
                return View(vm);
            }

            newImagePath = uploadResult.SavedPaths[0];
            user.ProfileImageUrl = newImagePath;
        }
        else if (vm.RemoveProfileImage)
        {
            user.ProfileImageUrl = null;
        }

        user.FullName = vm.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(vm.PhoneNumber) ? null : vm.PhoneNumber.Trim();

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(newImagePath))
            {
                _fileStorage.DeleteFile(newImagePath);
            }

            foreach (var error in updateResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(vm);
        }

        // Clean up replaced or removed old avatar after DB save succeeds
        if (!string.IsNullOrWhiteSpace(oldImagePath) && oldImagePath != user.ProfileImageUrl)
        {
            _fileStorage.DeleteFile(oldImagePath);
        }

        TempData["SuccessMessage"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Profile));
    }
}
