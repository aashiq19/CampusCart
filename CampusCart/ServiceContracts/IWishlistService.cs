using CampusCart.DTOs.Products;
using CampusCart.ViewModels;

namespace CampusCart.ServiceContracts;

public interface IWishlistService
{
    Task<WishlistViewModel> GetWishlistAsync(string userId);
    Task<HashSet<int>> GetSavedProductIdsAsync(string userId);
    Task<ServiceResult> AddAsync(int productId, string userId);
    Task<ServiceResult> RemoveAsync(int productId, string userId);
}
