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
    private readonly UserManager<ApplicationUser> _userManager;

    public PurchaseRequestsController(IPurchaseRequestService requestService, UserManager<ApplicationUser> userManager)
    {
        _requestService = requestService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();

        return View(await _requestService.GetDashboardRequestsAsync(userId));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int productId)
    {
        var vm = await _requestService.GetCreateFormAsync(productId);
        return vm is null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePurchaseRequestViewModel vm)
    {
        string? userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();

        if (!ModelState.IsValid) return View(vm);

        var result = await _requestService.CreateRequestAsync(
            vm.ProductId, userId, vm.ProposedPrice, vm.Message);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error ?? "Could not submit purchase request.";
            return RedirectToAction("Details", "Products", new { id = vm.ProductId });
        }

        TempData["SuccessMessage"] = "Purchase request sent to the seller.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel(int id)
    {
        return RunAsync(u => _requestService.CancelRequestAsync(id, u),
                 "Purchase request cancelled.", "Could not cancel request.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Accept(int id)
    {
        return RunAsync(u => _requestService.AcceptRequestAsync(id, u),
                 "Request accepted and listing marked as Reserved.", "Could not accept request.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(int id)
    {
        return RunAsync(u => _requestService.RejectRequestAsync(id, u),
                     "Purchase request rejected.", "Could not reject request.");
    }

    // Shared helper: resolve user, call service, set TempData, redirect.
    private async Task<IActionResult> RunAsync(Func<string, Task<DTOs.Products.ServiceResult>> action, string successMessage, string fallbackError)
    {
        string? userId = _userManager.GetUserId(User);
        if (userId is null) return Challenge();

        var result = await action(userId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Success ? successMessage : (result.Error ?? fallbackError);

        return RedirectToAction(nameof(Index));
    }
}
