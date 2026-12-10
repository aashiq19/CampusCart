using CampusCart.DTOs.Products;
using CampusCart.Enums;
using CampusCart.Models;
using CampusCart.ServiceContracts;
using CampusCart.Services.ServiceContracts;
using CampusCart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CampusCart.Services;

public class ProductService : IProductService
{
    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _fileStorage;

    private readonly IUserService _userService;
    public ProductService(ApplicationDbContext context, IFileStorageService fileStorage, IUserService userService)
    {
        _context = context;
        _fileStorage = fileStorage;
        _userService = userService;
    }
    public async Task<List<Product>> GetCatalogAsync(
        ProductFilterDto filter,
        string? currentUserId = null,
        bool isAdmin = false)
    {
        IQueryable<Product> query = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images.OrderBy(i => i.DisplayOrder));

        // Public catalog hides Removed items; owners/admins can opt in to view their own listings
        if (!isAdmin)
        {
            if (!string.IsNullOrWhiteSpace(currentUserId) && filter.IncludeUnavailableForOwner)
            {
                query = query.Where(p =>
                    p.Status != ProductStatus.Removed || p.SellerId == currentUserId);
            }
            else
            {
                query = query.Where(p => p.Status != ProductStatus.Removed);
            }
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(p => p.Status == filter.Status.Value);
        }

        if (filter.CategoryId.HasValue && filter.CategoryId.Value > 0)
        {
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);
        }

        if (filter.Condition.HasValue)
        {
            query = query.Where(p => p.Condition == filter.Condition.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SellerId))
        {
            query = query.Where(p => p.SellerId == filter.SellerId);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(p => p.Price >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= filter.MaxPrice.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            string term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(p =>
                p.Title.ToLower().Contains(term) ||
                p.Description.ToLower().Contains(term) ||
                p.Category.Name.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id, string? currentUserId = null, bool isAdmin = false)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images.OrderBy(i => i.DisplayOrder))
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            return null;
        }

        bool isOwner = !string.IsNullOrWhiteSpace(currentUserId) && product.SellerId == currentUserId;
        if (product.Status == ProductStatus.Removed && !isOwner && !isAdmin)
        {
            return null;
        }

        return product;
    }

    public async Task<List<Product>> GetBySellerAsync(string sellerId)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Images.OrderBy(i => i.DisplayOrder))
            .Where(p => p.SellerId == sellerId && p.Status != ProductStatus.Removed)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<ServiceResult> CreateAsync(ProductCreateDto dto, string sellerId)
    {
        if (string.IsNullOrWhiteSpace(sellerId))
        {
            return ServiceResult.Fail("Authenticated user is required to create a listing.");
        }

        if (dto.Price <= 0)
        {
            return ServiceResult.Fail("Price must be greater than zero.");
        }

        bool categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
        if (!categoryExists)
        {
            return ServiceResult.Fail("Selected category does not exist.");
        }

        var product = new Product
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Price = dto.Price,
            Condition = dto.Condition,
            Status = ProductStatus.Available,
            CategoryId = dto.CategoryId,
            SellerId = sellerId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        for (int i = 0; i < dto.SavedImagePaths.Count; i++)
        {
            string path = dto.SavedImagePaths[i].Trim();
            if (string.IsNullOrWhiteSpace(path)) continue;

            product.Images.Add(new ProductImage
            {
                ImagePath = path,
                IsPrimary = i == 0,
                DisplayOrder = i,
                UploadedAt = DateTime.UtcNow
            });
        }

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        return ServiceResult.Ok(product.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int productId, ProductUpdateDto dto, string currentUserId, bool isAdmin)
    {
        var product = await _context.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
        {
            return ServiceResult.Fail("Listing not found.");
        }

        if (product.SellerId != currentUserId && !isAdmin)
        {
            return ServiceResult.Fail("You are not authorized to edit this listing.");
        }

        if (dto.Price <= 0)
        {
            return ServiceResult.Fail("Price must be greater than zero.");
        }

        bool categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
        if (!categoryExists)
        {
            return ServiceResult.Fail("Selected category does not exist.");
        }

        product.Title = dto.Title.Trim();
        product.Description = dto.Description.Trim();
        product.Price = dto.Price;
        product.Condition = dto.Condition;
        product.CategoryId = dto.CategoryId;
        product.Status = dto.Status;
        product.UpdatedAt = DateTime.UtcNow;

        if (dto.NewImagePaths.Count > 0)
        {
            int nextOrder = product.Images.Count > 0
                ? product.Images.Max(i => i.DisplayOrder) + 1
                : 0;

            bool hasPrimary = product.Images.Any(i => i.IsPrimary);

            foreach (var rawPath in dto.NewImagePaths)
            {
                string path = rawPath.Trim();
                if (string.IsNullOrWhiteSpace(path)) continue;

                product.Images.Add(new ProductImage
                {
                    ImagePath = path,
                    IsPrimary = !hasPrimary,
                    DisplayOrder = nextOrder++,
                    UploadedAt = DateTime.UtcNow
                });
                hasPrimary = true;
            }
        }

        await _context.SaveChangesAsync();
        return ServiceResult.Ok(product.Id);
    }

    public async Task<ServiceResult> UpdateStatusAsync(int productId, ProductStatus newStatus, string currentUserId, bool isAdmin)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
        {
            return ServiceResult.Fail("Listing not found.");
        }

        if (product.SellerId != currentUserId && !isAdmin)
        {
            return ServiceResult.Fail("You are not authorized to change this listing's status.");
        }

        product.Status = newStatus;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok(product.Id);
    }

    public async Task<ServiceResult> SoftDeleteAsync(int productId, string currentUserId, bool isAdmin)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
        {
            return ServiceResult.Fail("Listing not found.");
        }

        if (product.SellerId != currentUserId && !isAdmin)
        {
            return ServiceResult.Fail("You are not authorized to remove this listing.");
        }

        product.Status = ProductStatus.Removed;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok(product.Id);
    }

    public async Task<ServiceResult> DeleteImageAsync(
    int productId,
    int imageId,
    string userId,
    bool isAdmin = false)
    {
        var product = await _context.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
        {
            return ServiceResult.Fail("Listing not found.");
        }

        if (!isAdmin && product.SellerId != userId)
        {
            return ServiceResult.Fail("You do not have permission to modify images for this listing.");
        }

        var targetImage = product.Images.FirstOrDefault(i => i.Id == imageId);
        if (targetImage is null)
        {
            return ServiceResult.Fail("Image not found on this listing.");
        }

        bool wasPrimary = targetImage.IsPrimary;
        string imagePath = targetImage.ImagePath;

        _context.ProductImages.Remove(targetImage);

        // Promote another image to primary cover if the deleted one was primary
        if (wasPrimary)
        {
            var nextCover = product.Images
                .Where(i => i.Id != imageId)
                .OrderBy(i => i.Id)
                .FirstOrDefault();

            if (nextCover is not null)
            {
                nextCover.IsPrimary = true;
            }
        }

        product.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Delete physical file after DB commit succeeds
        _fileStorage.DeleteFile(imagePath);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetPrimaryImageAsync(
        int productId,
        int imageId,
        string userId,
        bool isAdmin = false)
    {
        var product = await _context.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
        {
            return ServiceResult.Fail("Listing not found.");
        }

        if (!isAdmin && product.SellerId != userId)
        {
            return ServiceResult.Fail("You do not have permission to modify images for this listing.");
        }

        var targetImage = product.Images.FirstOrDefault(i => i.Id == imageId);
        if (targetImage is null)
        {
            return ServiceResult.Fail("Image not found on this listing.");
        }

        foreach (var img in product.Images)
        {
            img.IsPrimary = img.Id == imageId;
        }

        product.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ProductDetailsViewModel?> GetDetailsAsync(
        int id, string? currentUserId = null, bool isAdmin = false)
    {
        var product = await GetByIdAsync(id, currentUserId, isAdmin);
        if (product is null)
        {
            return null;
        }

        var seller = await _userService.GetSellerSummaryAsync(product.SellerId);
        if (seller is null)
        {
            return null;
        }

        var moreFromSeller = await _context.Products
            .AsNoTracking()
            .Include(p => p.Images.OrderBy(i => i.DisplayOrder))
            .Where(p => p.SellerId == product.SellerId
                        && p.Id != product.Id
                        && p.Status == ProductStatus.Available)
            .OrderByDescending(p => p.CreatedAt)
            .Take(4)
            .ToListAsync();

        var related = await _context.Products
            .AsNoTracking()
            .Include(p => p.Images.OrderBy(i => i.DisplayOrder))
            .Where(p => p.CategoryId == product.CategoryId
                        && p.Id != product.Id
                        && p.SellerId != product.SellerId
                        && p.Status == ProductStatus.Available)
            .OrderByDescending(p => p.CreatedAt)
            .Take(4)
            .ToListAsync();

        bool isWishlisted = !string.IsNullOrEmpty(currentUserId) &&
            await _context.WishlistItems
            .AnyAsync(wi => wi.Wishlist.UserId == currentUserId && wi.ProductId == product.Id);

        return new ProductDetailsViewModel
        {
            Product = product,
            Seller = seller,
            MoreFromSeller = moreFromSeller,
            RelatedProducts = related,
            IsWishlisted = isWishlisted
        };
    }
}
