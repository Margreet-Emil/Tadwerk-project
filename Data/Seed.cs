using Microsoft.AspNetCore.Identity;
using Tadweerk.Models;

namespace Tadweerk.Data;

public static class Seed
{
    public static void Run(AppDbContext db, IPasswordHasher<AppUser> hasher)
    {
        if (db.Users.Any()) return;

        AppUser U(string name, string email, string pw, string role, bool company = false, int coins = 0, int vouchers = 0, string phone = "", string address = "")
        {
            var u = new AppUser { FullName = name, Email = email, Role = role, IsCompany = company, Coins = coins, Vouchers = vouchers, Phone = phone, Address = address };
            u.PasswordHash = hasher.HashPassword(u, pw);
            return u;
        }

        var admin = U("TADWEERK Admin", "admin@tadweerk.com", "Admin@123", Roles.Admin);
        var collector = U("Collector Omar", "collector@tadweerk.com", "Collector@123", Roles.Collector);
        var delivery = U("Delivery Hany", "delivery@tadweerk.com", "Delivery@123", Roles.Delivery, phone: "01000000011");
        var customer = U("Customer Mona", "customer@tadweerk.com", "Customer@123", Roles.Customer, false, 340, 2, "01000000001", "12 Nile St, Cairo");
        var company = U("GreenPlast Company", "company@tadweerk.com", "Company@123", Roles.Customer, true, 0, 0, "01000000002", "GreenPlast warehouse, 10th of Ramadan");
        var factory = U("Partner Recycling Factory", "factory@tadweerk.com", "Factory@123", Roles.Business);
        db.Users.AddRange(admin, collector, delivery, customer, company, factory);

 var plastic     = new Material { Name = "Plastic",     StockKg = 500, CoinsPerKg = 10, KgPerLiter = 0.03 };
var paper       = new Material { Name = "Paper",       StockKg = 120, CoinsPerKg = 6 };
var metal       = new Material { Name = "Metal",       StockKg = 45,  CoinsPerKg = 15 };
var glass       = new Material { Name = "Glass",       StockKg = 80,  CoinsPerKg = 2 };
var electronics = new Material { Name = "Electronics", StockKg = 0,   CoinsPerKg = 20 };
        db.Materials.AddRange(plastic, paper, metal, glass, electronics);

        FinishedGood G(string name, string tag, int price, int stock, string img, string desc) =>
            new FinishedGood { Name = name, MaterialTag = tag, PriceCoins = price, Stock = stock, ImageFile = img, Description = desc };
        var tote = G("Tote bag", "Plastic", 440, 10, "tote-bag.jpg", "Woven from recycled plastic fibre.");
        var notebook = G("Notebook", "Paper", 180, 10, "notebook.jpg", "Recycled paper pages, hard cover.");
        var cup = G("Cup", "Plastic", 160, 15, "cup.jpg", "Light everyday cup, recycled plastic.");
        var goods = new[]
        {
            tote, notebook,
            G("Water bottle", "Plastic", 400, 8, "water-bottle.jpg", "Reusable bottle from recycled plastic."),
            G("Desk pen holder", "Paper", 300, 6, "desk-pen-holder.jpg", "Pressed recycled paper pulp."),
            G("Power bank", "Electronics", 800, 4, "power-bank.jpg", "Built with recovered electronic parts."),
            G("Headphones", "Electronics", 700, 3, "headphones.jpg", "Assembled from recovered components."),
            G("Phone holder", "Plastic", 240, 12, "phone-holder.jpg", "Sturdy desk stand from recycled plastic."),
            cup,
            G("Photo frame", "Paper", 260, 9, "photo-frame.jpg", "Frame made from recycled paper board."),
            G("Gift boxes", "Paper", 240, 12, "gift-boxes.jpg", "Set of sturdy kraft gift boxes from recycled paper."),
            G("Paper lamp", "Paper", 500, 6, "paper-lamp.jpg", "Warm woven lamp shade crafted from recycled paper."),
            G("Glass vase", "Glass", 440, 8, "glass-vase.jpg", "Handcrafted decorative vase from melted recycled glass."),
            G("Storage jars", "Glass", 360, 10, "storage-jars.jpg", "Airtight kitchen jars made from 100% recycled glass."),
            G("Bluetooth speaker", "Electronics", 900, 5, "bluetooth-speaker.jpg", "Compact wireless speaker built from recovered electronics."),
            G("LED desk lamp", "Electronics", 600, 7, "led-lamp.jpg", "Energy-saving desk lamp assembled from recycled components.")
        };
        db.FinishedGoods.AddRange(goods);
        db.SaveChanges();

        var now = DateTime.UtcNow;
        db.PickupRequests.AddRange(
            // finished history: the customer already completed pickups
            new PickupRequest { UserId = customer.Id, MaterialId = paper.Id, InputMode = "Weight", EstimatedKg = 5, ActualKg = 5, CoinsAwarded = 75, Status = PickupStatus.Collected, CollectorId = collector.Id, Address = "12 Nile St, Cairo", CreatedAt = now.AddDays(-9) },
            new PickupRequest { UserId = customer.Id, MaterialId = plastic.Id, InputMode = "Count", Count = 5, BottleLiters = 1, EstimatedKg = 0.15, ActualKg = 0.2, CoinsAwarded = 8, Status = PickupStatus.Collected, CollectorId = collector.Id, Address = "12 Nile St, Cairo", CreatedAt = now.AddDays(-5) },
            // live demo items
            new PickupRequest { UserId = customer.Id, MaterialId = paper.Id, InputMode = "Weight", EstimatedKg = 3, Status = PickupStatus.Approved, CollectorId = collector.Id, Address = "12 Nile St, Cairo", CreatedAt = now.AddDays(-1) },
            new PickupRequest { UserId = customer.Id, MaterialId = metal.Id, InputMode = "Weight", EstimatedKg = 1, Address = "12 Nile St, Cairo", CreatedAt = now.AddHours(-5) },
            new PickupRequest { UserId = company.Id, MaterialId = plastic.Id, InputMode = "Weight", EstimatedKg = 500, Address = "GreenPlast warehouse, 10th of Ramadan", CreatedAt = now.AddHours(-3) });

        db.BusinessRequests.AddRange(
            new BusinessRequest { BusinessId = factory.Id, MaterialId = paper.Id, RequestedKg = 100, Status = BizStatus.Delivered, CreatedAt = now.AddDays(-8) },
            // the factory asked for 1 ton but only 0.5 ton is in stock
            new BusinessRequest { BusinessId = factory.Id, MaterialId = plastic.Id, RequestedKg = 1000, OfferedKg = 500, Status = BizStatus.PartialOffer, CreatedAt = now.AddHours(-2) });

        db.Shipments.AddRange(
            new Shipment { BusinessId = factory.Id, FinishedGoodId = tote.Id, Quantity = 10, Received = true, CreatedAt = now.AddDays(-4) },
            new Shipment { BusinessId = factory.Id, FinishedGoodId = notebook.Id, Quantity = 5, Received = false, CreatedAt = now.AddDays(-1) });

        // a finished order (no review yet, so the customer sees the "leave a review" prompt)
        db.Purchases.Add(new Purchase { UserId = customer.Id, CustomerName = customer.FullName, Phone = customer.Phone, FinishedGoodId = cup.Id, Quantity = 1, PaidWith = "Coins", Amount = cup.PriceCoins, Status = OrderStatus.Confirmed, DeliveryId = delivery.Id, Address = customer.Address, CreatedAt = now.AddDays(-3) });
        // live demo orders for the delivery person and the admin
        var frame = goods.First(x => x.Name == "Photo frame");
        notebook.Stock--; frame.Stock--;
        db.Purchases.AddRange(
            new Purchase { UserId = customer.Id, CustomerName = customer.FullName, Phone = customer.Phone, FinishedGoodId = notebook.Id, Quantity = 1, PaidWith = "Cash", Amount = Rates.EgpFor(notebook.PriceCoins), Status = OrderStatus.Assigned, DeliveryId = delivery.Id, Address = customer.Address, CreatedAt = now.AddHours(-20) },
            new Purchase { UserId = customer.Id, CustomerName = customer.FullName, Phone = customer.Phone, FinishedGoodId = frame.Id, Quantity = 1, PaidWith = "Cash", Amount = Rates.EgpFor(frame.PriceCoins), Status = OrderStatus.Pending, Address = customer.Address, CreatedAt = now.AddHours(-4) });
        db.SaveChanges();
    }
}
