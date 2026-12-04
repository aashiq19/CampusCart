using CampusCart.Enums;
using CampusCart.ServiceContracts;
using CampusCart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CampusCart.Services;


public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;

    public UserService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SellerSummaryViewModel?> GetSellerSummaryAsync(string sellerId)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == sellerId)
            .Select(u => new SellerSummaryViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                ProfileImageUrl = u.ProfileImageUrl,
                AverageRating = u.AverageRating,
                MemberSince = u.CreatedAt,
                AccountStatus = u.AccountStatus,
                ReviewCount = _context.Reviews.Count(r => r.SellerId == u.Id),
                ActiveListings = _context.Products.Count(p =>
                    p.SellerId == u.Id &&
                    (p.Status == ProductStatus.Available || p.Status == ProductStatus.Reserved)),
                SoldCount = _context.Products.Count(p =>
                    p.SellerId == u.Id && p.Status == ProductStatus.Sold)
            })
            .FirstOrDefaultAsync();
    }

    public async Task<SellerProfileViewModel?> GetSellerProfileAsync(
        string sellerId, ProductStatus? statusFilter, bool isAdmin)
    {
        var seller = await GetSellerSummaryAsync(sellerId);
        if (seller is null)
        {
            return null;
        }

        // Suspended accounts are hidden from everyone except admins
        if (seller.AccountStatus == AccountStatus.Suspended && !isAdmin)
        {
            return null;
        }

        IQueryable<Models.Product> query = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Images.OrderBy(i => i.DisplayOrder))
            .Where(p => p.SellerId == sellerId);

        // Removed listings only visible to admins
        if (!isAdmin)
        {
            query = query.Where(p => p.Status != ProductStatus.Removed);
        }

        if (statusFilter.HasValue)
        {
            query = query.Where(p => p.Status == statusFilter.Value);
        }

        return new SellerProfileViewModel
        {
            Seller = seller,
            StatusFilter = statusFilter,
            Listings = await query.OrderByDescending(p => p.CreatedAt).ToListAsync()
        };
    }
}