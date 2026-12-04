using CampusCart.Enums;
using CampusCart.ViewModels;

namespace CampusCart.ServiceContracts;

public interface IUserService
{

    Task<SellerSummaryViewModel?> GetSellerSummaryAsync(string sellerId);
    Task<SellerProfileViewModel?> GetSellerProfileAsync(string sellerId, ProductStatus? statusFilter, bool isAdmin);
}
