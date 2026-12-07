using System.Globalization;
using System.Security.Claims;

namespace Tadweerk.Models;

public static class Rates
{
    public const int VoucherCoins = 100;   // 1 voucher = 100 coins (change here)
    public static int VouchersFor(int coins) => (coins + VoucherCoins - 1) / VoucherCoins;
    // Factory selling prices in EGP per kg (change here)
    public static int PricePerKg(string? material) => (material ?? "").ToLowerInvariant() switch
    {
        "plastic" => 15,
        "paper" => 8,
        "metal" => 40,
        "glass" => 3,
        "electronics" => 60,
        _ => 10
    };
    public static int EgpFor(int coins) => Math.Max(10, (int)Math.Round(coins * 0.5));
}

public static class Fmt
{
    public static string Kg(double kg) =>
        kg >= 1000 ? (kg / 1000).ToString("0.##", CultureInfo.InvariantCulture) + " ton"
                   : kg.ToString("0.##", CultureInfo.InvariantCulture) + " kg";

    public static string Label(PickupStatus s) => s switch
    {
        PickupStatus.Pending => "Under review",
        PickupStatus.Approved => "Collector assigned",
        PickupStatus.Collected => "Collected",
        _ => "Rejected"
    };

    public static string Label(BizStatus s) => s switch
    {
        BizStatus.Pending => "Waiting for admin",
        BizStatus.PartialOffer => "Partial offer: your answer needed",
        BizStatus.Waiting => "Waiting for stock",
        BizStatus.Assigned => "Assigned to collector",
        BizStatus.PickedUp => "Picked up, on the way",
        BizStatus.Arrived => "Arrived, waiting for cash",
        BizStatus.Delivered => "Delivered",
        BizStatus.Declined => "Declined by business",
        _ => "Rejected"
    };

    public static string Label(OrderStatus s) => s switch
    {
        OrderStatus.Pending => "Order placed",
        OrderStatus.Assigned => "Assigned to delivery",
        OrderStatus.OutForDelivery => "Out for delivery",
        OrderStatus.Delivered => "Delivered — confirm receipt",
        OrderStatus.Confirmed => "Received",
        _ => "Cancelled"
    };

    public static string MaterialIcon(string? name) => (name ?? "").ToLowerInvariant() switch
    {
        "plastic" => "♻️",
        "paper" => "📄",
        "glass" => "🫙",
        "metal" => "⚙️",
        "electronics" => "🔌",
        _ => "📦"
    };

    public static string Initials(string? name)
    {
        var parts = (name ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? "?" : (parts[0][0].ToString() + (parts.Length > 1 ? parts[^1][0].ToString() : "")).ToUpperInvariant();
    }

    public static int UserId(this ClaimsPrincipal p) => int.Parse(p.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
