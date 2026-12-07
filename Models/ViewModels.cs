namespace Tadweerk.Models;

public class HomeVm
{
    public List<FinishedGood> Goods { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double TotalKg { get; set; }
    public int Recyclers { get; set; }
    public int GoodsDelivered { get; set; }
    public int Pickups { get; set; }
}
public class AboutVm
{
    public double TotalKg { get; set; }
    public int Recyclers { get; set; }
    public int GoodsDelivered { get; set; }
    public int Pickups { get; set; }
}
public class CustomerVm
{
    public AppUser User { get; set; } = null!;
    public List<Material> Materials { get; set; } = new();
    public List<PickupRequest> Requests { get; set; } = new();
    public List<Purchase> Purchases { get; set; } = new();
    public HashSet<int> ReviewedPurchaseIds { get; set; } = new();
    public HashSet<int> ReviewedPickupIds { get; set; } = new();
    public int? PromptPurchaseId { get; set; }   // just confirmed: ask for a review right away
}
public class ShopVm
{
    public List<FinishedGood> Goods { get; set; } = new();
    public AppUser? User { get; set; }
}
public class AdminVm
{
    public List<PickupRequest> Pickups { get; set; } = new();
    public List<AppUser> Customers { get; set; } = new();
    public List<AppUser> Collectors { get; set; } = new();
    public List<AppUser> DeliveryStaff { get; set; } = new();
    public List<AppUser> Businesses { get; set; } = new();
    public List<BusinessRequest> BizRequests { get; set; } = new();
    public List<Shipment> Shipments { get; set; } = new();
    public List<Material> Materials { get; set; } = new();
    public List<Purchase> Orders { get; set; } = new();
    public int FactoryRevenue { get; set; }   // cash collected from factories
    public int ShopRevenue { get; set; }      // cash collected from shop orders
}
public class AdminUserDetailsVm
{
    public AppUser User { get; set; } = null!;
    public List<PickupRequest> Pickups { get; set; } = new();
    public List<Purchase> Orders { get; set; } = new();
    public List<BusinessRequest> BizRequests { get; set; } = new();
    public List<Shipment> Shipments { get; set; } = new();
}
public class CollectorVm
{
    public List<BusinessRequest> FactoryJobs { get; set; } = new();
    public List<PickupRequest> Pickups { get; set; } = new();
}
public class DeliveryVm
{
    public List<Purchase> ToStart { get; set; } = new();      // assigned, not picked up yet
    public List<Purchase> OnTheWay { get; set; } = new();     // out for delivery
    public List<Purchase> Done { get; set; } = new();         // delivered / confirmed (recent)
}
public class BusinessVm
{
    public List<Material> Materials { get; set; } = new();
    public List<BusinessRequest> Requests { get; set; } = new();
    public List<Shipment> Shipments { get; set; } = new();
    public List<FinishedGood> Goods { get; set; } = new();
}
