
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var connStr = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=tadweerk.db";

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connStr));
builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
    });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();

    db.Database.EnsureCreated();
    UpgradeOldDatabase(db);
    Seed.Run(db, hasher);
    EnsureExtraCatalog(db);
    EnsureDeliveryUser(db, hasher);
    EnsureRequestPrices(db);
}

// Open requests created before prices existed get today's price.
static void EnsureRequestPrices(AppDbContext db)
{
    var open = db.BusinessRequests.Include(r => r.Material)
        .Where(r => r.UnitPrice == 0 && (r.Status == BizStatus.Pending || r.Status == BizStatus.PartialOffer || r.Status == BizStatus.Waiting))
        .ToList();
    foreach (var r in open) r.UnitPrice = Rates.PricePerKg(r.Material!.Name);

    // Factory jobs belong to collectors: unfinished ones given to anyone else return to the admin.
    var wrong = db.BusinessRequests.Include(r => r.Material)
        .Where(r => (r.Status == BizStatus.Assigned || r.Status == BizStatus.PickedUp || r.Status == BizStatus.Arrived)
            && r.Delivery!.Role != Roles.Collector)
        .ToList();
    foreach (var r in wrong)
    {
        r.Material!.StockKg += r.RequestedKg;
        r.Status = BizStatus.Pending;
        r.DeliveryId = null;
    }
    db.SaveChanges();
}

static void EnsureDeliveryUser(AppDbContext db, IPasswordHasher<AppUser> hasher)
{
    if (db.Users.Any(u => u.Role == Roles.Delivery)) return;

    var u = new AppUser
    {
        FullName = "Delivery Hany",
        Email = "delivery@tadweerk.com",
        Role = Roles.Delivery,
        Phone = "01000000011"
    };

    u.PasswordHash = hasher.HashPassword(u, "Delivery@123");
    db.Users.Add(u);
    db.SaveChanges();
}

static void EnsureExtraCatalog(AppDbContext db)
{
    if (!db.Materials.Any(m => m.Name == "Glass"))
    {
        db.Materials.Add(new Material
        {
            Name = "Glass",
            StockKg = 80,
            CoinsPerKg = 25
        });
    }

    var extras = new[]
    {
        new FinishedGood { Name = "Gift boxes", MaterialTag = "Paper", PriceCoins = 110, Stock = 12, ImageFile = "gift-boxes.jpg", Description = "Set of sturdy kraft gift boxes from recycled paper." },
        new FinishedGood { Name = "Paper lamp", MaterialTag = "Paper", PriceCoins = 220, Stock = 6, ImageFile = "paper-lamp.jpg", Description = "Warm woven lamp shade crafted from recycled paper." },
        new FinishedGood { Name = "Glass vase", MaterialTag = "Glass", PriceCoins = 190, Stock = 8, ImageFile = "glass-vase.jpg", Description = "Handcrafted decorative vase from melted recycled glass." },
        new FinishedGood { Name = "Storage jars", MaterialTag = "Glass", PriceCoins = 160, Stock = 10, ImageFile = "storage-jars.jpg", Description = "Airtight kitchen jars made from 100% recycled glass." },
        new FinishedGood { Name = "Bluetooth speaker", MaterialTag = "Electronics", PriceCoins = 480, Stock = 5, ImageFile = "bluetooth-speaker.jpg", Description = "Compact wireless speaker built from recovered electronics." },
        new FinishedGood { Name = "LED desk lamp", MaterialTag = "Electronics", PriceCoins = 360, Stock = 7, ImageFile = "led-lamp.jpg", Description = "Energy-saving desk lamp assembled from recycled components." }
    };

    var existing = db.FinishedGoods
        .Select(g => g.Name)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    foreach (var g in extras)
    {
        if (!existing.Contains(g.Name))
            db.FinishedGoods.Add(g);
    }

    // Update prices of existing products
    var prices = new Dictionary<string, int>
    { ["Bluetooth speaker"] = 900,
    ["Headphones"] = 700,
    ["Power bank"] = 800,
    ["LED desk lamp"] = 600,
    ["Paper lamp"] = 500,
    ["Glass vase"] = 440,
    ["Storage jars"] = 360,
    ["Water bottle"] = 400,
    ["Phone holder"] = 240,
    ["Notebook"] = 180,
    ["Gift boxes"] = 240,
    ["Cup"] = 160,
    ["Tote bag"] = 440,
    ["Photo frame"] = 260,
    ["Desk pen holder"] = 300
};
    

    foreach (var item in db.FinishedGoods)
    {
        if (prices.TryGetValue(item.Name, out var price))
        {
            item.PriceCoins = price;
        }
    }

    // Sample reviews so the home page is not empty on the very first run.
    // Real reviews are written by customers from their own page after an order.
    if (!db.Reviews.Any())
    {
        db.Reviews.AddRange(
            new Review
            {
                AuthorName = "Mona Hassan",
                RoleLabel = "Recycler & Customer",
                Rating = 5,
                Comment = "Super easy pickup! The collector confirmed the weight at my door and I redeemed my coins for a recycled tote bag and glass vase.",
                CreatedAt = DateTime.UtcNow.AddDays(-6)
            },
            new Review
            {
                AuthorName = "Karim Adel",
                RoleLabel = "Verified customer",
                Rating = 5,
                Comment = "I didn't even have coins yet, so I ordered the recycled notebook and LED desk lamp with Cash on Delivery and confirmed receipt when they arrived.",
                CreatedAt = DateTime.UtcNow.AddDays(-4)
            },
            new Review
            {
                AuthorName = "GreenPlast Factory",
                RoleLabel = "Partner Factory",
                Rating = 5,
                Comment = "The instant stock check saves us so much time. When we need plastic or paper, we know right away what's available.",
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            },
            new Review
            {
                AuthorName = "Sara Nabil",
                RoleLabel = "Verified customer",
                Rating = 5,
                Comment = "Love the quality of the recycled glass jars and paper gift boxes. Great initiative turning waste into useful products!",
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            }
        );
    }

    db.SaveChanges();
}

// Old tadweerk.db files keep working:
// every new column is added if it is missing.
static void UpgradeOldDatabase(AppDbContext db)
{
    var conn = db.Database.GetDbConnection();

    if (conn.State != System.Data.ConnectionState.Open)
        conn.Open();

    void Exec(string sql)
    {
        using var c = conn.CreateCommand();
        c.CommandText = sql;
        c.ExecuteNonQuery();
    }

    HashSet<string> Columns(string table)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using var c = conn.CreateCommand();
        c.CommandText = $"PRAGMA table_info({table});";

        using var r = c.ExecuteReader();

        while (r.Read())
            set.Add(r.GetString(1));

        return set;
    }

    void AddIfMissing(string table, string column, string ddl)
    {
        var cols = Columns(table);

        if (cols.Count == 0 || cols.Contains(column))
            return;

        Exec($"ALTER TABLE {table} ADD COLUMN {column} {ddl};");
    }

    Exec(@"CREATE TABLE IF NOT EXISTS ""Reviews"" (
        ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Reviews"" PRIMARY KEY AUTOINCREMENT,
        ""AuthorName"" TEXT NOT NULL,
        ""RoleLabel"" TEXT NOT NULL,
        ""Rating"" INTEGER NOT NULL,
        ""Comment"" TEXT NOT NULL,
        ""CreatedAt"" TEXT NOT NULL
    );");

    AddIfMissing("Purchases", "Status", "INTEGER NOT NULL DEFAULT 0");
    AddIfMissing("Purchases", "CustomerName", "TEXT NOT NULL DEFAULT ''");
    AddIfMissing("Purchases", "Address", "TEXT NOT NULL DEFAULT ''");
    AddIfMissing("Purchases", "Phone", "TEXT NOT NULL DEFAULT ''");
    AddIfMissing("Purchases", "DeliveryId", "INTEGER NULL REFERENCES Users(Id)");
    AddIfMissing("BusinessRequests", "UnitPrice", "INTEGER NOT NULL DEFAULT 0");
    AddIfMissing("BusinessRequests", "DeliveryId", "INTEGER NULL REFERENCES Users(Id)");
    AddIfMissing("BusinessRequests", "PaidAt", "TEXT NULL");
    AddIfMissing("Users", "Phone", "TEXT NOT NULL DEFAULT ''");
    AddIfMissing("Users", "Address", "TEXT NOT NULL DEFAULT ''");
    AddIfMissing("PickupRequests", "ItemName", "TEXT NOT NULL DEFAULT ''");
    AddIfMissing("Reviews", "UserId", "INTEGER NULL");
    AddIfMissing("Reviews", "PurchaseId", "INTEGER NULL");
    AddIfMissing("Reviews", "PickupId", "INTEGER NULL");

    // Orders that an older version had given to a collector go back to the admin.
    if (Columns("Purchases").Contains("DeliveryId"))
    {
        Exec("UPDATE Purchases SET Status = 0 WHERE Status = 1 AND DeliveryId IS NULL;");
    }
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    "default",
    "{controller=Home}/{action=Index}/{id?}");

app.Run();
