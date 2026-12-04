using CampusCart.DTOs.Products;
using CampusCart.Enums;
using CampusCart.Models;
using CampusCart.ViewModels;
namespace CampusCart.Services.ServiceContracts;

public interface IProductService
{
    Task<List<Product>> GetCatalogAsync(ProductFilterDto filter, string? currentUserId = null, bool isAdmin = false);
    Task<Product?> GetByIdAsync(int id, string? currentUserId = null, bool isAdmin = false);
    Task<List<Product>> GetBySellerAsync(string sellerId);
    Task<ServiceResult> CreateAsync(ProductCreateDto dto, string sellerId);
    Task<ServiceResult> UpdateAsync(int productId, ProductUpdateDto dto, string currentUserId, bool isAdmin);
    Task<ServiceResult> UpdateStatusAsync(int productId, ProductStatus newStatus, string currentUserId, bool isAdmin);
    Task<ServiceResult> SoftDeleteAsync(int productId, string currentUserId, bool isAdmin);
    Task<ServiceResult> DeleteImageAsync(int productId, int imageId, string userId, bool isAdmin = false);
    Task<ServiceResult> SetPrimaryImageAsync(int productId, int imageId, string userId, bool isAdmin = false);

    Task<ProductDetailsViewModel?> GetDetailsAsync(int id, string? currentUserId = null, bool isAdmin = false);
}
