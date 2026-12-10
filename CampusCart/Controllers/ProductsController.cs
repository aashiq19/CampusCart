using CampusCart.Data;
using CampusCart.DTOs.Products;
using CampusCart.Enums;
using CampusCart.Models;
using CampusCart.ServiceContracts;
using CampusCart.Services;
using CampusCart.Services.ServiceContracts;
using CampusCart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusCart.Controllers;

public class ProductsController : Controller
{
    private readonly IProductService _productService;
    private readonly IFileStorageService _fileStorage;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWishlistService _wishlistService;

    public ProductsController(IProductService productService,
        ApplicationDbContext context, UserManager<ApplicationUser> userManager,
        IFileStorageService fileStorage, IWishlistService wishlistService)
    {
        _productService = productService;
        _context = context;
        _userManager = userManager;
        _fileStorage = fileStorage;
        _wishlistService = wishlistService;
    }

    // GET: /Products
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(ProductFilterDto filter)
    {
        string? currentUserId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
        bool isAdmin = User.IsInRole(AppRoles.Admin);

        var products = await _productService.GetCatalogAsync(filter, currentUserId, isAdmin);

        ViewBag.Categories = await GetCategorySelectListAsync(filter.CategoryId);
        ViewBag.Filter = filter;

        ViewBag.WishlistedIds = currentUserId is null
            ? new HashSet<int>()
            : await _wishlistService.GetSavedProductIdsAsync(currentUserId);

        return View(products);
    }

    // GET: /Products/Details/5
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        string? currentUserId = User.Identity?.IsAuthenticated == true
            ? _userManager.GetUserId(User)
            : null;
        bool isAdmin = User.IsInRole(AppRoles.Admin);

        var vm = await _productService.GetDetailsAsync(id, currentUserId, isAdmin);
        return vm is null ? NotFound() : View(vm);
    }

    // GET: /Products/MyListings
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> MyListings()
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var listings = await _productService.GetBySellerAsync(userId);
        return View(listings);
    }

    // GET: /Products/Create
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> Create()
    {
        var vm = new ProductCreateViewModel
        {
            Categories = await GetCategorySelectListAsync()
        };

        return View(vm);
    }

    // POST: /Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> Create(ProductCreateViewModel vm)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            vm.Categories = await GetCategorySelectListAsync(vm.CategoryId);
            return View(vm);
        }

        // Plug in IFileStorageService here to save vm.ImageFiles and populate SavedImagePaths
        // Inside POST Create(ProductCreateViewModel vm):
        var uploadResult = await _fileStorage.SaveProductImagesAsync(vm.ImageFiles);
        if (!uploadResult.Success)
        {
            ModelState.AddModelError(nameof(vm.ImageFiles), uploadResult.Error ?? "Image upload failed.");
            vm.Categories = await GetCategorySelectListAsync(vm.CategoryId);
            return View(vm);
        }

        var dto = new ProductCreateDto
        {
            Title = vm.Title,
            Description = vm.Description,
            Price = vm.Price,
            Condition = vm.Condition,
            CategoryId = vm.CategoryId,
            SavedImagePaths = uploadResult.SavedPaths
        };

        var result = await _productService.CreateAsync(dto, userId);
        if (!result.Success)
        {
            // Clean up saved files if DB save fails
            foreach (var path in uploadResult.SavedPaths)
            {
                _fileStorage.DeleteFile(path);
            }

            ModelState.AddModelError(string.Empty, result.Error ?? "Could not create listing.");
            vm.Categories = await GetCategorySelectListAsync(vm.CategoryId);
            return View(vm);
        }
        // Plug in IFileStorageService here to save vm.ImageFiles and populate SavedImagePaths

        TempData["SuccessMessage"] = "Your listing has been published.";
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    // GET: /Products/Edit/5
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        bool isAdmin = User.IsInRole(AppRoles.Admin);
        var product = await _productService.GetByIdAsync(id, userId, isAdmin);
        if (product is null)
        {
            return NotFound();
        }

        if (product.SellerId != userId && !isAdmin)
        {
            return Forbid();
        }

        var vm = new ProductEditViewModel
        {
            Id = product.Id,
            Title = product.Title,
            Description = product.Description,
            Price = product.Price,
            Condition = product.Condition,
            CategoryId = product.CategoryId,
            Status = product.Status,
            ExistingImages = product.Images.ToList(),
            Categories = await GetCategorySelectListAsync(product.CategoryId)
        };

        return View(vm);
    }

    // POST: /Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> Edit(int id, ProductEditViewModel vm)
    {
        if (id != vm.Id)
        {
            return BadRequest();
        }

        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            vm.Categories = await GetCategorySelectListAsync(vm.CategoryId);
            return View(vm);
        }

        var uploadResult = await _fileStorage.SaveProductImagesAsync(vm.NewImageFiles);
        if (!uploadResult.Success)
        {
            ModelState.AddModelError(nameof(vm.NewImageFiles), uploadResult.Error ?? "Image upload failed.");
            vm.Categories = await GetCategorySelectListAsync(vm.CategoryId);
            return View(vm);
        }

        var dto = new ProductUpdateDto
        {
            Title = vm.Title,
            Description = vm.Description,
            Price = vm.Price,
            Condition = vm.Condition,
            CategoryId = vm.CategoryId,
            Status = vm.Status,
            NewImagePaths = uploadResult.SavedPaths
        };

        bool isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await _productService.UpdateAsync(id, dto, userId, isAdmin);
        if (!result.Success)
        {
            // Roll back newly uploaded files if the service update fails
            foreach (var path in uploadResult.SavedPaths)
            {
                _fileStorage.DeleteFile(path);
            }

            ModelState.AddModelError(string.Empty, result.Error ?? "Could not update listing.");
            vm.Categories = await GetCategorySelectListAsync(vm.CategoryId);
            return View(vm);
        }

        TempData["SuccessMessage"] = "Listing updated.";
        return RedirectToAction(nameof(Details), new { id });
    }
    // POST: /Products/UpdateStatus/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> UpdateStatus(int id, ProductStatus status)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        bool isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await _productService.UpdateStatusAsync(id, status, userId, isAdmin);

        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success
            ? $"Listing marked as {status}."
            : (result.Error ?? "Could not update status.");

        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Products/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> Delete(int id)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        bool isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await _productService.SoftDeleteAsync(id, userId, isAdmin);

        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success
            ? "Listing removed."
            : (result.Error ?? "Could not remove listing.");

        return RedirectToAction(nameof(Index));
    }

    // POST: /Products/SetPrimaryImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> SetPrimaryImage(int productId, int imageId)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        bool isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await _productService.SetPrimaryImageAsync(productId, imageId, userId, isAdmin);

        if (result.Success)
        {
            TempData["SuccessMessage"] = "Cover photo updated.";
        }
        else
        {
            TempData["ErrorMessage"] = result.Error ?? "Could not update cover photo.";
        }

        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    // POST: /Products/DeleteImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
    public async Task<IActionResult> DeleteImage(int productId, int imageId)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        bool isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await _productService.DeleteImageAsync(productId, imageId, userId, isAdmin);

        if (result.Success)
        {
            TempData["SuccessMessage"] = "Photo deleted.";
        }
        else
        {
            TempData["ErrorMessage"] = result.Error ?? "Could not delete photo.";
        }

        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    private async Task<IEnumerable<SelectListItem>> GetCategorySelectListAsync(int? selectedId = null)
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
                Selected = selectedId.HasValue && c.Id == selectedId.Value
            }).ToListAsync();
    }
}
