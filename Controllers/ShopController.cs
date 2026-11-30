using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

public class ShopController : Controller
{
    private readonly AppDbContext _db;
    public ShopController(AppDbContext db) => _db = db;

    // Anyone can look at the goods. Buying needs a logged-in customer with a saved phone and address.
    public async Task<IActionResult> Index()
    {
        AppUser? u = null;
        if (User.Identity?.IsAuthenticated == true && User.IsInRole(Roles.Customer))
        {
            var id = User.UserId();
            u = await _db.Users.FirstAsync(x => x.Id == id);
        }
        return View(new ShopVm { Goods = await _db.FinishedGoods.OrderBy(g => g.Name).ToListAsync(), User = u });
    }

    [HttpPost]
    public async Task<IActionResult> Buy(int id, string? payWith)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            TempData["err"] = "Please log in to order. Your saved address is used for delivery.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Index), "Shop") });
        }
        if (!User.IsInRole(Roles.Customer))
        {
            TempData["err"] = "Only customer accounts can order finished goods.";
            return RedirectToAction(nameof(Index));
        }

        var uid = User.UserId();
        var u = await _db.Users.FirstAsync(x => x.Id == uid);
        if (!u.HasDeliveryProfile)
        {
            TempData["err"] = "Before you order, please add your phone number and delivery address.";
            return RedirectToAction("Profile", "Customer", new { returnUrl = Url.Action(nameof(Index), "Shop") });
        }

        var g = await _db.FinishedGoods.FindAsync(id);
        if (g == null || g.Stock <= 0) { TempData["err"] = "This item is out of stock."; return RedirectToAction(nameof(Index)); }

        int amount;
        if (payWith == "Cash")
        {
            amount = Rates.EgpFor(g.PriceCoins);
        }
        else if (payWith == "Vouchers")
        {
            amount = Rates.VouchersFor(g.PriceCoins);
            if (u.Vouchers < amount) { TempData["err"] = "Not enough vouchers."; return RedirectToAction(nameof(Index)); }
            u.Vouchers -= amount;
        }
        else
        {
            payWith = "Coins";
            amount = g.PriceCoins;
            if (u.Coins < amount) { TempData["err"] = "Not enough coins."; return RedirectToAction(nameof(Index)); }
            u.Coins -= amount;
        }

        g.Stock--;
        _db.Purchases.Add(new Purchase
        {
            UserId = u.Id,
            CustomerName = u.FullName,
            Phone = u.Phone,
            FinishedGoodId = g.Id,
            Quantity = 1,
            PaidWith = payWith,
            Amount = amount,
            Status = OrderStatus.Pending,
            Address = u.Address,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["ok"] = payWith == "Cash"
            ? $"Order placed for {g.Name} ({amount} EGP on delivery)! The admin will assign a delivery person."
            : $"Order placed for {g.Name}! The admin will assign a delivery person.";
        return RedirectToAction("Index", "Customer");
    }
}
