using CampusCart.DTOs.Products;
using CampusCart.Enums;
using CampusCart.Models;
using CampusCart.ServiceContracts;
using CampusCart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CampusCart.Services;

public class WishlistService : IWishlistService
{
    private readonly ApplicationDbContext _context;

    public WishlistService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<WishlistViewModel> GetWishlistAsync(string userId)
    {
        var items = await _context.WishlistItems
            .AsNoTracking()
            .Where(wi => wi.Wishlist.UserId == userId
                         && wi.Product.Status != ProductStatus.Removed)
            .OrderByDescending(wi => wi.AddedAt)
            .Select(wi => new WishlistItemViewModel
            {
                ProductId = wi.ProductId,
                Title = wi.Product.Title,
                Price = wi.Product.Price,
                Condition = wi.Product.Condition,
                Status = wi.Product.Status,
                CategoryName = wi.Product.Category.Name,
                SellerId = wi.Product.SellerId,
                SellerName = wi.Product.Seller.FullName,
                ImagePath = wi.Product.Images
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.DisplayOrder)
                    .Select(i => i.ImagePath)
                    .FirstOrDefault(),
                AddedAt = wi.AddedAt
            })
            .ToListAsync();

        return new WishlistViewModel { Items = items };
    }

    public async Task<HashSet<int>> GetSavedProductIdsAsync(string userId)
    {
        var ids = await _context.WishlistItems
            .AsNoTracking()
            .Where(wi => wi.Wishlist.UserId == userId)
            .Select(wi => wi.ProductId)
            .ToListAsync();

        return ids.ToHashSet();
    }

    public async Task<ServiceResult> AddAsync(int productId, string userId)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Where(p => p.Id == productId)
            .Select(p => new { p.SellerId, p.Status })
            .FirstOrDefaultAsync();

        if (product is null || product.Status == ProductStatus.Removed)
        {
            return ServiceResult.Fail("Listing not found.");
        }

        if (product.SellerId == userId)
        {
            return ServiceResult.Fail("You cannot save your own listing to a wishlist.");
        }

        var wishlist = await _context.Wishlists.FirstOrDefaultAsync(w => w.UserId == userId);

        if (wishlist is null)
        {
            wishlist = new Wishlist { UserId = userId };
            _context.Wishlists.Add(wishlist);
        }
        else
        {
            bool alreadySaved = await _context.WishlistItems
                .AnyAsync(wi => wi.WishlistId == wishlist.Id && wi.ProductId == productId);

            if (alreadySaved)
            {
                return ServiceResult.Ok(); // idempotent
            }
        }

        wishlist.Items.Add(new WishlistItem
        {
            ProductId = productId,
            AddedAt = DateTime.UtcNow
        });
        wishlist.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Unique index (WishlistId, ProductId) hit by a double-click race: already saved.
            return ServiceResult.Ok();
        }

        return ServiceResult.Ok(productId);
    }

    public async Task<ServiceResult> RemoveAsync(int productId, string userId)
    {
        var item = await _context.WishlistItems
            .Include(wi => wi.Wishlist)
            .FirstOrDefaultAsync(wi => wi.Wishlist.UserId == userId && wi.ProductId == productId);

        if (item is null)
        {
            return ServiceResult.Fail("This item is not in your wishlist.");
        }

        _context.WishlistItems.Remove(item);
        item.Wishlist.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ServiceResult.Ok();
    }


}
