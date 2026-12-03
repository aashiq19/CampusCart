using CampusCart.DTOs.Products;
using CampusCart.Models;
using CampusCart.ViewModels;



namespace CampusCart.ServiceContracts;

public interface IPurchaseRequestService
{
    Task<CreatePurchaseRequestViewModel?> GetCreateFormAsync(int productId);
    Task<ServiceResult> CreateRequestAsync(int productId, string buyerId, decimal? proposedPrice, string? message);
    Task<PurchaseRequestDashboardViewModel> GetDashboardRequestsAsync(string userId);
    Task<ServiceResult> CancelRequestAsync(int requestId, string buyerId);
    Task<ServiceResult> AcceptRequestAsync(int requestId, string sellerId);
    Task<ServiceResult> RejectRequestAsync(int requestId, string sellerId);
}
