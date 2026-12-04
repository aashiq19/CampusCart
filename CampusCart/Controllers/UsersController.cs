using CampusCart.Data;
using CampusCart.Enums;
using CampusCart.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusCart.Controllers;

public class UsersController : Controller
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    // GET: /Users/Seller/{id}?status=Sold
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Seller(string id, ProductStatus? status = null)
    {
        var vm = await _userService.GetSellerProfileAsync(id, status, User.IsInRole(AppRoles.Admin));
        return vm is null ? NotFound() : View(vm);
    }

}
