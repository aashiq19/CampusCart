using CampusCart.Enums;
using CampusCart.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security;

namespace CampusCart.Data;

public class DbSeeder {
    private const string DemoPassword = "Demo@12345";

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var environment = services.GetRequiredService<IHostEnvironment>();
        var webEnv = services.GetRequiredService<IWebHostEnvironment>();

        if (environment.IsDevelopment())
        {
            await context.Database.EnsureDeletedAsync(); // reset db every run (comment out to persist data)
        }
        await context.Database.MigrateAsync();

        await SeedRolesAsync(roleManager);
        await SeedAdminUserAsync(userManager, configuration);
        await SeedCategoriesAsync(context);
        await SeedDemoDataAsync(context, userManager, configuration, webEnv);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { AppRoles.Student, AppRoles.Admin })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedAdminUserAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration)
    {
        string adminEmail = configuration["SeedAdmin:Email"] ?? "admin@campuscart.edu";
        string adminPassword = configuration["SeedAdmin:Password"] ?? "Admin@12345";
        string adminFullName = configuration["SeedAdmin:FullName"] ?? "CampusCart Admin";
        string adminStudentId = configuration["SeedAdmin:StudentId"] ?? "ADMIN-0001";

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = adminFullName,
                StudentId = adminStudentId,
                AccountStatus = AccountStatus.Active,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed admin user: {string.Join("; ", result.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }
    }

    private static async Task SeedCategoriesAsync(ApplicationDbContext context)
    {
        var defaults = new List<Category>
        {
            new() { Name = "Textbooks & Course Notes", Description = "Printed textbooks, lab manuals, and semester study guides.", IsActive = true },
            new() { Name = "Electronics & Gadgets", Description = "Calculators, chargers, headphones, keyboards, and peripherals.", IsActive = true },
            new() { Name = "Lab & Engineering Gear", Description = "Arduino kits, breadboards, multimeters, lab coats, and drafting tools.", IsActive = true },
            new() { Name = "Dorm & Room Essentials", Description = "Desk lamps, fans, storage organizers, and small appliances.", IsActive = true },
            new() { Name = "Bags & Accessories", Description = "Laptop backpacks, sleeves, water bottles, and everyday carry.", IsActive = true },
            new() { Name = "Sports & Fitness", Description = "Badminton rackets, footballs, yoga mats, and gym gear.", IsActive = true },
            new() { Name = "Other Campus Items", Description = "Miscellaneous student items that do not fit other categories.", IsActive = true }
        };

        foreach (var category in defaults)
        {
            if (!await context.Categories.AnyAsync(c => c.Name == category.Name))
            {
                context.Categories.Add(category);
            }
        }

        await context.SaveChangesAsync();
    }

    // Creates the student if missing and makes sure they have the Student role.
    private static async Task<ApplicationUser> EnsureStudentAsync(
        UserManager<ApplicationUser> userManager,
        string email, string password, string fullName, string studentId, string? phone,
        decimal rating = 0m, AccountStatus status = AccountStatus.Active, int joinedDaysAgo = 30)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                StudentId = studentId,
                PhoneNumber = phone,
                AccountStatus = status,
                AverageRating = rating,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow.AddDays(-joinedDaysAgo)
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed user {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, AppRoles.Student))
        {
            await userManager.AddToRoleAsync(user, AppRoles.Student);
        }

        return user;
    }

    private static async Task SeedDemoDataAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        IWebHostEnvironment webEnv)
    {
        // ---------- Users ----------
        var aashiq = await EnsureStudentAsync(userManager,
            configuration["SeedStudent:Email"] ?? "a@g.bracu.ac.bd",
            configuration["SeedStudent:Password"] ?? "Ss@12345",
            configuration["SeedStudent:FullName"] ?? "Aashiq Rahman",
            configuration["SeedStudent:StudentId"] ?? "22101001",
            "01700000000", rating: 4.60m, joinedDaysAgo: 120);

        var nusrat = await EnsureStudentAsync(userManager, "nusrat@g.bracu.ac.bd", DemoPassword,
            "Nusrat Jahan", "22101002", "01711111111", rating: 4.80m, joinedDaysAgo: 90);
        var tanvir = await EnsureStudentAsync(userManager, "tanvir@g.bracu.ac.bd", DemoPassword,
            "Tanvir Ahmed", "22101003", "01722222222", rating: 4.20m, joinedDaysAgo: 75);
        var farhana = await EnsureStudentAsync(userManager, "farhana@g.bracu.ac.bd", DemoPassword,
            "Farhana Islam", "22101004", "01733333333", rating: 5.00m, joinedDaysAgo: 60);
        var rafiq = await EnsureStudentAsync(userManager, "rafiq@g.bracu.ac.bd", DemoPassword,
            "Rafiq Hasan", "22101005", "01744444444", joinedDaysAgo: 20);
        // Suspended account: demonstrates the login block and hidden seller profile
        await EnsureStudentAsync(userManager, "suspended@g.bracu.ac.bd", DemoPassword,
            "Mahmud Karim", "22101006", "01755555555", status: AccountStatus.Suspended, joinedDaysAgo: 45);

        // Demo data is only inserted into an empty marketplace (no duplicates on re-runs)
        if (await context.Products.AnyAsync())
        {
            return;
        }

        var cat = await context.Categories.AsNoTracking().ToDictionaryAsync(c => c.Name, c => c.Id);
        const string Books = "Textbooks & Course Notes";
        const string Electronics = "Electronics & Gadgets";
        const string Lab = "Lab & Engineering Gear";
        const string Dorm = "Dorm & Room Essentials";
        const string Bags = "Bags & Accessories";
        const string Sports = "Sports & Fitness";
        const string Other = "Other Campus Items";

        var now = DateTime.UtcNow;
        string webRoot = webEnv.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        Directory.CreateDirectory(Path.Combine(webRoot, "images", "products"));
        string[] palette = { "#1f6feb", "#2da44e", "#bc4c00", "#8250df", "#cf222e", "#0969da", "#1a7f37", "#9a6700" };
        int imageCounter = 0;

        string MakeImage(string title, int variant)
        {
            string color = palette[imageCounter++ % palette.Length];
            string shortTitle = title.Length > 30 ? title[..30] + "…" : title;
            string svg =
                "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"800\" height=\"600\" viewBox=\"0 0 800 600\">" +
                $"<rect width=\"800\" height=\"600\" fill=\"{color}\"/>" +
                $"<text x=\"400\" y=\"290\" fill=\"#ffffff\" font-size=\"38\" font-family=\"Arial, sans-serif\" text-anchor=\"middle\">{SecurityElement.Escape(shortTitle)}</text>" +
                $"<text x=\"400\" y=\"350\" fill=\"#ffffffcc\" font-size=\"24\" font-family=\"Arial, sans-serif\" text-anchor=\"middle\">CampusCart demo photo {variant}</text>" +
                "</svg>";

            string fileName = $"seed-{Guid.NewGuid():N}.svg";
            File.WriteAllText(Path.Combine(webRoot, "images", "products", fileName), svg);
            return $"/images/products/{fileName}";
        }

        var products = new List<Product>();

        Product AddProduct(ApplicationUser seller, string category, string title, string description,
            decimal price, ProductCondition condition, ProductStatus status, int daysAgo, int imageCount = 1)
        {
            var created = now.AddDays(-daysAgo);
            var product = new Product
            {
                Title = title,
                Description = description,
                Price = price,
                Condition = condition,
                Status = status,
                CategoryId = cat[category],
                SellerId = seller.Id,
                CreatedAt = created,
                UpdatedAt = created
            };

            for (int i = 0; i < imageCount; i++)
            {
                product.Images.Add(new ProductImage
                {
                    ImagePath = MakeImage(title, i + 1),
                    IsPrimary = i == 0,
                    DisplayOrder = i,
                    UploadedAt = created
                });
            }

            products.Add(product);
            return product;
        }

        // ---------- Aashiq's listings ----------
        var osBook = AddProduct(aashiq, Books, "Operating System Concepts (10th Edition)",
            "Clean hardcover reference copy with minimal pencil highlights. Great for OS and systems coursework.",
            650m, ProductCondition.Good, ProductStatus.Available, 12, imageCount: 2);
        var casio = AddProduct(aashiq, Electronics, "Casio fx-991EX Scientific Calculator",
            "Original slide cover included. Tested and working smoothly for exams and lab calculations.",
            1850m, ProductCondition.LikeNew, ProductStatus.Available, 10, imageCount: 2);
        var arduino = AddProduct(aashiq, Lab, "Arduino Uno R3 + Breadboard & Jumper Kit",
            "Includes Arduino Uno board, 830-point breadboard, LEDs, resistors, and Dupont jumper wires.",
            1400m, ProductCondition.Good, ProductStatus.Available, 8);
        var backpack = AddProduct(aashiq, Bags, "Water-Resistant 15.6-inch Laptop Backpack",
            "Padded laptop compartment, side bottle pocket, and sturdy zippers. Lightly used for one semester.",
            1100m, ProductCondition.LikeNew, ProductStatus.Reserved, 6);

        // ---------- Nusrat's listings ----------
        var clrs = AddProduct(nusrat, Books, "Introduction to Algorithms (CLRS) 3rd Edition",
            "Essential for CSE221. Some highlighting in the first six chapters, binding is solid.",
            900m, ProductCondition.Good, ProductStatus.Available, 9, imageCount: 2);
        var lamp = AddProduct(nusrat, Dorm, "LED Desk Lamp with USB Port",
            "Three brightness levels, flexible neck. Perfect for late-night study sessions.",
            450m, ProductCondition.LikeNew, ProductStatus.Available, 7);
        AddProduct(nusrat, Sports, "Non-slip Yoga Mat (6mm)",
            "Used for one semester. Already sold on campus, kept here for listing history.",
            350m, ProductCondition.Good, ProductStatus.Sold, 40);

        // ---------- Tanvir's listings ----------
        var mouse = AddProduct(tanvir, Electronics, "Logitech M331 Silent Wireless Mouse",
            "Silent clicks, battery included. Works with any USB port.",
            700m, ProductCondition.LikeNew, ProductStatus.Available, 5);
        var keyboard = AddProduct(tanvir, Electronics, "Redragon K552 Mechanical Keyboard",
            "Blue switches, TKL layout, RGB backlight. All keys working.",
            2800m, ProductCondition.Good, ProductStatus.Available, 4, imageCount: 2);
        var multimeter = AddProduct(tanvir, Lab, "Digital Multimeter DT830B",
            "Used for EEE lab. Probes included, accurate readings.",
            550m, ProductCondition.Fair, ProductStatus.Available, 11);
        AddProduct(tanvir, Bags, "Padded 14-inch Laptop Sleeve",
            "Sold to a classmate last month.",
            400m, ProductCondition.Good, ProductStatus.Sold, 35);
        AddProduct(tanvir, Books, "Calculus Early Transcendentals (Old Edition)",
            "Removed by the seller. Visible only to the owner and admins.",
            300m, ProductCondition.Fair, ProductStatus.Removed, 50);

        // ---------- Farhana's listings ----------
        var fan = AddProduct(farhana, Dorm, "Table Fan (12-inch, 3 speed)",
            "Quiet motor, great for hostel rooms. Reserved for a buyer on campus.",
            1200m, ProductCondition.Good, ProductStatus.Reserved, 6);
        var racket = AddProduct(farhana, Sports, "Yonex Badminton Racket Set (2 rackets + shuttles)",
            "Two rackets with covers and a tube of shuttlecocks.",
            1600m, ProductCondition.LikeNew, ProductStatus.Available, 3, imageCount: 2);
        var notes = AddProduct(farhana, Books, "Discrete Mathematics Handwritten Notes (Full Semester)",
            "Neat, topic-wise notes with solved past questions. Scanned copy also available.",
            250m, ProductCondition.Good, ProductStatus.Available, 2);
        AddProduct(farhana, Bags, "Stainless Steel Water Bottle (750ml)",
            "Keeps drinks cold for 12 hours.",
            500m, ProductCondition.BrandNew, ProductStatus.Available, 1);

        // ---------- Rafiq's listings ----------
        AddProduct(rafiq, Lab, "Digital Logic Lab Kit (ICs + Breadboard)",
            "Includes 7400-series ICs, LEDs, switches and wires for CSE230 labs.",
            1300m, ProductCondition.Good, ProductStatus.Available, 4);
        AddProduct(rafiq, Electronics, "Wired Over-ear Headphones",
            "Comfortable cushions, 3.5mm jack, clear sound.",
            800m, ProductCondition.Fair, ProductStatus.Available, 2);
        AddProduct(rafiq, Other, "Student ID Card Holder + Lanyard Pack (5 pcs)",
            "Brand new, bought in bulk.",
            150m, ProductCondition.BrandNew, ProductStatus.Available, 1);

        context.Products.AddRange(products);
        await context.SaveChangesAsync(); // product Ids are generated here

        // ---------- Purchase requests (R6) ----------
        PurchaseRequest Req(Product p, ApplicationUser buyer, PurchaseRequestStatus status,
            decimal? proposed, string? message, int daysAgo)
        {
            var created = now.AddDays(-daysAgo);
            return new PurchaseRequest
            {
                ProductId = p.Id,
                BuyerId = buyer.Id,
                ProposedPrice = proposed,
                Message = message,
                Status = status,
                CreatedAt = created,
                RespondedAt = status == PurchaseRequestStatus.Pending ? null : created.AddHours(5)
            };
        }

        context.PurchaseRequests.AddRange(
            // Backpack: Nusrat accepted, Tanvir auto-rejected (listing is Reserved)
            Req(backpack, nusrat, PurchaseRequestStatus.Accepted, 1000m, "Can we meet near the library tomorrow at 2pm?", 5),
            Req(backpack, tanvir, PurchaseRequestStatus.Rejected, null, "Is it still available?", 5),
            // Casio calculator: two competing pending requests (demo Accept / Reject)
            Req(casio, tanvir, PurchaseRequestStatus.Pending, 1600m, "I can pick it up after my lab class.", 1),
            Req(casio, farhana, PurchaseRequestStatus.Pending, null, "Interested at the listed price.", 1),
            // Arduino kit: cancelled by the buyer
            Req(arduino, rafiq, PurchaseRequestStatus.Cancelled, 1200m, "Changed my mind, sorry.", 3),
            // OS book: pending request from Rafiq
            Req(osBook, rafiq, PurchaseRequestStatus.Pending, null, "Need it for this semester's OS course.", 1),
            // Aashiq as a buyer (shows "Sent Requests" for the test account)
            Req(keyboard, aashiq, PurchaseRequestStatus.Pending, 2500m, "Would you accept 2500?", 1),
            Req(fan, aashiq, PurchaseRequestStatus.Accepted, null, "I'll collect it from the cafeteria.", 4),
            Req(mouse, nusrat, PurchaseRequestStatus.Pending, null, null, 1)
        );

        // ---------- Wishlists (R5) ----------
        Wishlist MakeWishlist(ApplicationUser user, params Product[] saved) => new()
        {
            UserId = user.Id,
            UpdatedAt = now,
            Items = saved.Select((p, i) => new WishlistItem
            {
                ProductId = p.Id,
                AddedAt = now.AddHours(-(i + 1) * 6)
            }).ToList()
        };

        context.Wishlists.AddRange(
            MakeWishlist(aashiq, keyboard, clrs, racket, fan),
            MakeWishlist(nusrat, arduino, casio, notes),
            MakeWishlist(tanvir, osBook, lamp),
            MakeWishlist(farhana, multimeter)
        );

        await context.SaveChangesAsync();
    }
}

/*
Role	Email	Password	Use it to show
Admin	admin@campuscart.edu	Admin@12345	Admin mode in the navbar, and viewing or editing any listing
Student (your test account)	a@g.bracu.ac.bd	Ss@12345	Seller with 4 listings, incoming requests, sent requests, a wishlist
Student	nusrat@g.bracu.ac.bd	Demo@12345	Buyer with an accepted request, and a seller with sold history
Student	tanvir@g.bracu.ac.bd	Demo@12345	A rejected request, a Removed listing, and a pending offer
Student	farhana@g.bracu.ac.bd	Demo@12345	A Reserved listing, and a pending request
Student	rafiq@g.bracu.ac.bd	Demo@12345	A new user with a cancelled request
Suspended	suspended@g.bracu.ac.bd	Demo@12345	Login is blocked with the "account suspended" message
*/