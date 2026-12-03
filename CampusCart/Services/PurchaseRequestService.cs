using CampusCart.DTOs.Products;
using CampusCart.Enums;
using CampusCart.Models;
using CampusCart.ServiceContracts;
using CampusCart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CampusCart.Services;

public class PurchaseRequestService : IPurchaseRequestService
{
    private readonly ApplicationDbContext _context;

    public PurchaseRequestService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult> CreateRequestAsync(int productId, string buyerId, string? message)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
        {
            return ServiceResult.Fail("Listing not found.");
        }

        if (product.SellerId == buyerId)
        {
            return ServiceResult.Fail("You cannot submit a purchase request for your own listing.");
        }

        if (product.Status != ProductStatus.Available)
        {
            return ServiceResult.Fail("This item is no longer available for purchase requests.");
        }

        bool hasActiveRequest = await _context.PurchaseRequests.AnyAsync(pr =>
            pr.ProductId == productId &&
            pr.BuyerId == buyerId &&
            pr.Status == PurchaseRequestStatus.Pending);

        if (hasActiveRequest)
        {
            return ServiceResult.Fail("You already have a pending purchase request for this item.");
        }

        var request = new PurchaseRequest
        {
            ProductId = productId,
            BuyerId = buyerId,
            Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim(),
            Status = PurchaseRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.PurchaseRequests.Add(request);
        await _context.SaveChangesAsync();

        return ServiceResult.Ok(request.Id);
    }

    public async Task<PurchaseRequestDashboardViewModel> GetDashboardRequestsAsync(string userId)
    {
        var incoming = await _context.PurchaseRequests
            .Include(pr => pr.Product)
                .ThenInclude(p => p.Images)
            .Include(pr => pr.Buyer)
            .Where(pr => pr.Product.SellerId == userId)
            .OrderByDescending(pr => pr.CreatedAt)
            .ToListAsync();

        var sent = await _context.PurchaseRequests
            .Include(pr => pr.Product)
                .ThenInclude(p => p.Images)
            .Include(pr => pr.Product.Seller)
            .Where(pr => pr.BuyerId == userId)
            .OrderByDescending(pr => pr.CreatedAt)
            .ToListAsync();

        return new PurchaseRequestDashboardViewModel
        {
            IncomingRequests = incoming,
            SentRequests = sent
        };
    }

    public async Task<ServiceResult> CancelRequestAsync(int requestId, string buyerId)
    {
        var request = await _context.PurchaseRequests
            .Include(pr => pr.Product)
            .FirstOrDefaultAsync(pr => pr.Id == requestId);

        if (request is null)
        {
            return ServiceResult.Fail("Purchase request not found.");
        }

        if (request.BuyerId != buyerId)
        {
            return ServiceResult.Fail("You do not have permission to cancel this request.");
        }

        if (request.Status != PurchaseRequestStatus.Pending)
        {
            return ServiceResult.Fail("Only pending requests can be cancelled.");
        }

        request.Status = PurchaseRequestStatus.Cancelled;
        request.RespondedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AcceptRequestAsync(int requestId, string sellerId)
    {
        var request = await _context.PurchaseRequests
            .Include(pr => pr.Product)
            .FirstOrDefaultAsync(pr => pr.Id == requestId);

        if (request is null)
        {
            return ServiceResult.Fail("Purchase request not found.");
        }

        if (request.Product.SellerId != sellerId)
        {
            return ServiceResult.Fail("Only the listing seller can accept this request.");
        }

        if (request.Status != PurchaseRequestStatus.Pending)
        {
            return ServiceResult.Fail("This request is no longer pending.");
        }

        if (request.Product.Status != ProductStatus.Available)
        {
            return ServiceResult.Fail("Listing is not available to be reserved.");
        }

        await using var tx = await _context.Database.BeginTransactionAsync();

        request.Status = PurchaseRequestStatus.Accepted;
        request.RespondedAt = DateTime.UtcNow;

        request.Product.Status = ProductStatus.Reserved;
        request.Product.UpdatedAt = DateTime.UtcNow;

        var competingRequests = await _context.PurchaseRequests
            .Where(pr =>
                pr.ProductId == request.ProductId &&
                pr.Id != request.Id &&
                pr.Status == PurchaseRequestStatus.Pending)
            .ToListAsync();

        foreach (var other in competingRequests)
        {
            other.Status = PurchaseRequestStatus.Rejected;
            other.RespondedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectRequestAsync(int requestId, string sellerId)
    {
        var request = await _context.PurchaseRequests
            .Include(pr => pr.Product)
            .FirstOrDefaultAsync(pr => pr.Id == requestId);

        if (request is null)
        {
            return ServiceResult.Fail("Purchase request not found.");
        }

        if (request.Product.SellerId != sellerId)
        {
            return ServiceResult.Fail("Only the listing seller can reject this request.");
        }

        if (request.Status != PurchaseRequestStatus.Pending)
        {
            return ServiceResult.Fail("Only pending requests can be rejected.");
        }

        request.Status = PurchaseRequestStatus.Rejected;
        request.RespondedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CreateRequestAsync(int productId, string buyerId, decimal? proposedPrice, string? message)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
            return ServiceResult.Fail("Listing not found.");

        if (product.SellerId == buyerId)
            return ServiceResult.Fail("You cannot submit a purchase request for your own listing.");

        if (product.Status != ProductStatus.Available)
            return ServiceResult.Fail("This item is no longer available for purchase requests.");

        if (proposedPrice is <= 0)
            return ServiceResult.Fail("Proposed price must be greater than zero.");

        bool hasActiveRequest = await _context.PurchaseRequests.AnyAsync(pr =>
            pr.ProductId == productId &&
            pr.BuyerId == buyerId &&
            pr.Status == PurchaseRequestStatus.Pending);

        if (hasActiveRequest)
            return ServiceResult.Fail("You already have a pending purchase request for this item.");

        var request = new PurchaseRequest
        {
            ProductId = productId,
            BuyerId = buyerId,
            ProposedPrice = proposedPrice,
            Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim(),
            Status = PurchaseRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.PurchaseRequests.Add(request);
        await _context.SaveChangesAsync();

        return ServiceResult.Ok(request.Id);
    }

    public async Task<CreatePurchaseRequestViewModel?> GetCreateFormAsync(int productId)
    {
        return await _context.Products
        .AsNoTracking()
        .Where(p => p.Id == productId && p.Status != ProductStatus.Removed)
        .Select(p => new CreatePurchaseRequestViewModel
        {
            ProductId = p.Id,
            ProductTitle = p.Title,
            ProductPrice = p.Price,
            SellerName = p.Seller.FullName
        })
        .FirstOrDefaultAsync();
    }
}
