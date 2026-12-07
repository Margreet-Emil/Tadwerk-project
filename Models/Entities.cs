namespace Tadweerk.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Collector = "Collector";
    public const string Customer = "Customer";   // individual or company that hands over materials
    public const string Business = "Business";   // factory / partner that requests materials
    public const string Delivery = "Delivery";   // delivers finished goods to customers (no pickups)
}

public enum PickupStatus { Pending, Approved, Collected, Rejected }
public enum BizStatus { Pending, PartialOffer, Waiting, Delivered, Declined, Rejected, Assigned, PickedUp, Arrived }
// OutForDelivery is appended at the end so ids already stored in an old database keep their meaning
public enum OrderStatus { Pending, Assigned, Delivered, Confirmed, Cancelled, OutForDelivery }

public class AppUser
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Customer;
    public bool IsCompany { get; set; }
    public int Coins { get; set; }
    public int Vouchers { get; set; }
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public bool HasDeliveryProfile => !string.IsNullOrWhiteSpace(Phone) && !string.IsNullOrWhiteSpace(Address);
}

public class Material
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public double StockKg { get; set; }
    public int CoinsPerKg { get; set; }
    public double KgPerLiter { get; set; }   // > 0 only where "count of bottles" entry makes sense
}

public class PickupRequest
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public int MaterialId { get; set; }
    public Material? Material { get; set; }
    public string InputMode { get; set; } = "Weight";   // Weight, Count or Item
    public string ItemName { get; set; } = "";           // used when InputMode is Item
    public int? Count { get; set; }
    public double? BottleLiters { get; set; }
    public double EstimatedKg { get; set; }
    public double? ActualKg { get; set; }
    public int CoinsAwarded { get; set; }
    public PickupStatus Status { get; set; } = PickupStatus.Pending;
    public int? CollectorId { get; set; }
    public AppUser? Collector { get; set; }
    public string Address { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BusinessRequest
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public AppUser? Business { get; set; }
    public int MaterialId { get; set; }
    public Material? Material { get; set; }
    public double RequestedKg { get; set; }
    public double? OfferedKg { get; set; }
    public BizStatus Status { get; set; } = BizStatus.Pending;
    public int UnitPrice { get; set; }            // EGP per kg, saved when the request is made
    public int TotalPrice => (int)Math.Round(RequestedKg * UnitPrice);   // paid in cash
    public int? DeliveryId { get; set; }
    public AppUser? Delivery { get; set; }
    public DateTime? PaidAt { get; set; }         // set when the factory pays and receives
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class FinishedGood
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string MaterialTag { get; set; } = "";
    public int PriceCoins { get; set; }
    public int Stock { get; set; }
    public string ImageFile { get; set; } = "";   // file inside wwwroot/images/products
    public string Description { get; set; } = "";
}

public class Shipment
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public AppUser? Business { get; set; }
    public int FinishedGoodId { get; set; }
    public FinishedGood? FinishedGood { get; set; }
    public int Quantity { get; set; }
    public bool Received { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Purchase
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public int FinishedGoodId { get; set; }
    public FinishedGood? FinishedGood { get; set; }
    public int Quantity { get; set; } = 1;
    public string PaidWith { get; set; } = "Coins";
    public int Amount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public int? DeliveryId { get; set; }
    public AppUser? Delivery { get; set; }
    public string CustomerName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Review
{
    public int Id { get; set; }
    public string AuthorName { get; set; } = "";
    public string RoleLabel { get; set; } = "Customer";
    public int Rating { get; set; } = 5;
    public string Comment { get; set; } = "";
    public int? UserId { get; set; }       // set when written by a real customer after an order / pickup
    public int? PurchaseId { get; set; }   // the finished-goods order this review is about
    public int? PickupId { get; set; }     // or the pickup this review is about
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
