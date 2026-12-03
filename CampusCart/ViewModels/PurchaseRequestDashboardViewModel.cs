using CampusCart.Models;

namespace CampusCart.ViewModels;

public class PurchaseRequestDashboardViewModel
{
    public List<PurchaseRequest> IncomingRequests { get; set; } = new();
    public List<PurchaseRequest> SentRequests { get; set; } = new();
}
