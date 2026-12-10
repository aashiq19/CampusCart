using CampusCart.Data;
using CampusCart.DTOs.Products;
using CampusCart.Models;
using CampusCart.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusCart.Controllers;

[Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
public class WishlistController : Controller
{
    private readonly IWishlistService _wishlistService;
    private readonly UserManager<ApplicationUser> _userManager;

    public WishlistController(IWishlistService wishlistService, UserManager<ApplicationUser> userManager)
    {
        _wishlistService = wishlistService;
        _userManager = userManager;
    }
    // GET: /Wishlist
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();

        return View(await _wishlistService.GetWishlistAsync(userId));
    }

    // POST: /Wishlist/Add
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Add(int productId, string? returnUrl = null)
    {

        return RunAsync(u => _wishlistService.AddAsync(productId, u),
                 "Saved to your wishlist.", "Could not save this item.", returnUrl);
    }

    // POST: /Wishlist/Remove
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Remove(int productId, string? returnUrl = null)
    {
        return RunAsync(u => _wishlistService.RemoveAsync(productId, u),
                 "Removed from your wishlist.", "Could not remove this item.", returnUrl);
    }

    // Shared helper: resolve user, call service, set TempData, redirect back.
    private async Task<IActionResult> RunAsync(Func<string, Task<ServiceResult>> action,
        string successMessage, string fallbackError, string? returnUrl)
    {
        string? userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();

        var result = await action(userId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Success ? successMessage : (result.Error ?? fallbackError);

        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }
}
