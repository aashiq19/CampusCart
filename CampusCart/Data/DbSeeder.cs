using CampusCart.Enums;
using CampusCart.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusCart.Data;

public class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        var environment = services.GetRequiredService<IHostEnvironment>();
        if (environment.IsDevelopment())
        {
            await context.Database.EnsureDeletedAsync();// reset db everytime
        }
        // Apply pending EF Core migrations automatically on startup
        await context.Database.MigrateAsync();

        await SeedRolesAsync(roleManager);
        await SeedAdminUserAsync(userManager, configuration);
        var testStudent = await SeedTestStudentAsync(userManager, configuration);
        await SeedCategoriesAsync(context);

        if (testStudent is not null)
        {
            await SeedSampleProductsAsync(context, testStudent.Id);
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles = { AppRoles.Student, AppRoles.Admin };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedAdminUserAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        string adminEmail = configuration["SeedAdmin:Email"] ?? "admin@campuscart.edu";
        string adminPassword = configuration["SeedAdmin:Password"] ?? "Admin@12345";
        string adminFullName = configuration["SeedAdmin:FullName"] ?? "CampusCart Admin";
        string adminStudentId = configuration["SeedAdmin:StudentId"] ?? "ADMIN-0001";

        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin is null)
        {
            var adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = adminFullName,
                StudentId = adminStudentId,
                AccountStatus = AccountStatus.Active,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                string errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed admin user: {errors}");
            }

            existingAdmin = adminUser;
        }

        if (!await userManager.IsInRoleAsync(existingAdmin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(existingAdmin, AppRoles.Admin);
        }
    }

    private static async Task<ApplicationUser?> SeedTestStudentAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        string studentEmail = configuration["SeedStudent:Email"] ?? "a@g.bracu.ac.bd";
        string studentPassword = configuration["SeedStudent:Password"] ?? "Ss@12345";
        string studentFullName = configuration["SeedStudent:FullName"] ?? "Aashiq ";
        string studentId = configuration["SeedStudent:StudentId"] ?? "22101001";

        var existingStudent = await userManager.FindByEmailAsync(studentEmail);
        if (existingStudent is null)
        {
            var studentUser = new ApplicationUser
            {
                UserName = studentEmail,
                Email = studentEmail,
                FullName = studentFullName,
                StudentId = studentId,
                PhoneNumber = "01700000000",
                AccountStatus = AccountStatus.Active,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(studentUser, studentPassword);
            if (!createResult.Succeeded)
            {
                string errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed test student user: {errors}");
            }

            existingStudent = studentUser;
        }

        if (!await userManager.IsInRoleAsync(existingStudent, AppRoles.Student))
        {
            await userManager.AddToRoleAsync(existingStudent, AppRoles.Student);
        }

        return existingStudent;
    }

    private static async Task SeedCategoriesAsync(ApplicationDbContext context)
    {
        var defaultCategories = new List<Category>
            {
                new() { Name = "Textbooks & Course Notes", Description = "Printed textbooks, lab manuals, and semester study guides.", IsActive = true },
                new() { Name = "Electronics & Gadgets", Description = "Calculators, chargers, headphones, keyboards, and peripherals.", IsActive = true },
                new() { Name = "Lab & Engineering Gear", Description = "Arduino kits, breadboards, multimeters, lab coats, and drafting tools.", IsActive = true },
                new() { Name = "Dorm & Room Essentials", Description = "Desk lamps, fans, storage organizers, and small appliances.", IsActive = true },
                new() { Name = "Bags & Accessories", Description = "Laptop backpacks, sleeves, water bottles, and everyday carry.", IsActive = true },
                new() { Name = "Sports & Fitness", Description = "Badminton rackets, footballs, yoga mats, and gym gear.", IsActive = true },
                new() { Name = "Other Campus Items", Description = "Miscellaneous student items that do not fit other categories.", IsActive = true }
            };

        foreach (var category in defaultCategories)
        {
            bool exists = await EntityFrameworkQueryableExtensions.AnyAsync(
                context.Categories,
                c => c.Name == category.Name);

            if (!exists)
            {
                context.Categories.Add(category);
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedSampleProductsAsync(ApplicationDbContext context, string sellerId)
    {
        //bool hasAnyProducts = await EntityFrameworkQueryableExtensions.AnyAsync(context.Products);// it will persist everything
        bool hasAnyProducts = false; // this will cause restoration of db
        if (hasAnyProducts)
        {
            return;
        }

        var categories = await context.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Name, c => c.Id);

        int textbooksId = categories.GetValueOrDefault("Textbooks & Course Notes", 1);
        int electronicsId = categories.GetValueOrDefault("Electronics & Gadgets", textbooksId);
        int labGearId = categories.GetValueOrDefault("Lab & Engineering Gear", textbooksId);
        int bagsId = categories.GetValueOrDefault("Bags & Accessories", textbooksId);

        var now = DateTime.UtcNow;

        var sampleProducts = new List<Product>
            {
                new()
                {
                    Title = "Operating System Concepts (10th Edition)",
                    Description = "Clean hardcover reference copy with minimal pencil highlights. Great for OS and systems coursework.",
                    Price = 650.00m,
                    Condition = ProductCondition.Good,
                    Status = ProductStatus.Available,
                    CategoryId = textbooksId,
                    SellerId = sellerId,
                    CreatedAt = now.AddDays(-5),
                    UpdatedAt = now.AddDays(-5)
                },
                new()
                {
                    Title = "Casio fx-991EX Scientific Calculator",
                    Description = "Original slide cover included. Tested and working smoothly for exams and lab calculations.",
                    Price = 1850.00m,
                    Condition = ProductCondition.LikeNew,
                    Status = ProductStatus.Available,
                    CategoryId = electronicsId,
                    SellerId = sellerId,
                    CreatedAt = now.AddDays(-4),
                    UpdatedAt = now.AddDays(-4)
                },
                new()
                {
                    Title = "Arduino Uno R3 + Breadboard & Jumper Kit",
                    Description = "Includes Arduino Uno board, 830-point breadboard, LEDs, resistors, and Dupont jumper wires.",
                    Price = 1400.00m,
                    Condition = ProductCondition.Good,
                    Status = ProductStatus.Available,
                    CategoryId = labGearId,
                    SellerId = sellerId,
                    CreatedAt = now.AddDays(-2),
                    UpdatedAt = now.AddDays(-2)
                },
                new()
                {
                    Title = "Water-Resistant 15.6-inch Laptop Backpack",
                    Description = "Padded laptop compartment, side bottle pocket, and sturdy zippers. Lightly used for one semester.",
                    Price = 1100.00m,
                    Condition = ProductCondition.LikeNew,
                    Status = ProductStatus.Reserved,
                    CategoryId = bagsId,
                    SellerId = sellerId,
                    CreatedAt = now.AddDays(-1),
                    UpdatedAt = now.AddDays(-1)
                }
            };

        context.Products.AddRange(sampleProducts);
        await context.SaveChangesAsync();
    }
}
