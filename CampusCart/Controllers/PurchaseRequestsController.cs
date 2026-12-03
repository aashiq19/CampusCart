using CampusCart.Data;
using CampusCart.Models;
using CampusCart.ServiceContracts;
using CampusCart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCart.Controllers;

[Authorize(Roles = $"{AppRoles.Student},{AppRoles.Admin}")]
public class PurchaseRequestsController : Controller
{
    private readonly IPurchaseRequestService _requestService;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PurchaseRequestsController(IPurchaseRequestService requestService, ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _requestService = requestService;
        _context = context;
        _userManager = userManager;
    }

    // GET: /PurchaseRequests
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var vm = await _requestService.GetDashboardRequestsAsync(userId);
        return View(vm);
    }

    // GET: /PurchaseRequests/Create?productId=5
    [HttpGet]
    public async Task<IActionResult> Create(int productId)
    {
        var product = await _context.Products
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
        {
            return NotFound();
        }

        var vm = new CreatePurchaseRequestViewModel
        {
            ProductId = product.Id,
            ProductTitle = product.Title,
            ProductPrice = product.Price,
            SellerName = product.Seller?.FullName ?? "Student Seller"
        };

        return View(vm);
    }

    // POST: /PurchaseRequests/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePurchaseRequestViewModel vm)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        var result = await _requestService.CreateRequestAsync(vm.ProductId, userId, vm.Message);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error ?? "Could not submit purchase request.";
            return RedirectToAction("Details", "Products", new { id = vm.ProductId });
        }

        TempData["SuccessMessage"] = "Purchase request sent to the seller.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /PurchaseRequests/Cancel/10
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var result = await _requestService.CancelRequestAsync(id, userId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success ? "Purchase request cancelled." : (result.Error ?? "Could not cancel request.");

        return RedirectToAction(nameof(Index));
    }

    // POST: /PurchaseRequests/Accept/10
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var result = await _requestService.AcceptRequestAsync(id, userId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success ? "Request accepted and listing marked as Reserved." : (result.Error ?? "Could not accept request.");

        return RedirectToAction(nameof(Index));
    }

    // POST: /PurchaseRequests/Reject/10
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        string? userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var result = await _requestService.RejectRequestAsync(id, userId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success ? "Purchase request rejected." : (result.Error ?? "Could not reject request.");

        return RedirectToAction(nameof(Index));
    }
}
