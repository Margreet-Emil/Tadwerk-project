using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

[Authorize(Roles = Roles.Customer)]
public class CustomerController : Controller
{
    private readonly AppDbContext _db;
    public CustomerController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var id = User.UserId();
        var vm = new CustomerVm
        {
            User = await _db.Users.FirstAsync(u => u.Id == id),
            Materials = await _db.Materials.OrderBy(m => m.Name).ToListAsync(),
            Requests = await _db.PickupRequests.Include(r => r.Material).Where(r => r.UserId == id).OrderByDescending(r => r.Id).ToListAsync(),
            Purchases = await _db.Purchases.Include(p => p.FinishedGood).Include(p => p.Delivery).Where(p => p.UserId == id).OrderByDescending(p => p.Id).ToListAsync()
        };
        var reviews = await _db.Reviews.Where(r => r.UserId == id).Select(r => new { r.PurchaseId, r.PickupId }).ToListAsync();
        vm.ReviewedPurchaseIds = reviews.Where(r => r.PurchaseId != null).Select(r => r.PurchaseId!.Value).ToHashSet();
        vm.ReviewedPickupIds = reviews.Where(r => r.PickupId != null).Select(r => r.PickupId!.Value).ToHashSet();
        if (TempData["reviewPurchase"] is int pid && !vm.ReviewedPurchaseIds.Contains(pid)) vm.PromptPurchaseId = pid;
        return View(vm);
    }

    // ── Profile: phone + delivery address, saved once and used for every order ──
    [HttpGet]
    public async Task<IActionResult> Profile(string? returnUrl)
    {
        var id = User.UserId();
        ViewBag.ReturnUrl = returnUrl;
        return View(await _db.Users.FirstAsync(u => u.Id == id));
    }

    [HttpPost]
    public async Task<IActionResult> Profile(string? fullName, string? phone, string? address, string? returnUrl)
    {
        var id = User.UserId();
        var u = await _db.Users.FirstAsync(x => x.Id == id);
        var digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(fullName) || digits.Length < 8 || string.IsNullOrWhiteSpace(address) || address.Trim().Length < 8)
        {
            TempData["err"] = "Please enter your name, a valid phone number and a full address (street, area, city).";
            return RedirectToAction(nameof(Profile), new { returnUrl });
        }
        u.FullName = fullName.Trim();
        u.Phone = phone!.Trim();
        u.Address = address.Trim();
        await _db.SaveChangesAsync();
        TempData["ok"] = "Saved. You can order and request pickups now.";
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ConfirmOrder(int id)
    {
        var me = User.UserId();
        var o = await _db.Purchases.Include(x => x.FinishedGood)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == me && x.Status == OrderStatus.Delivered);
        if (o == null) return RedirectToAction(nameof(Index));

        o.Status = OrderStatus.Confirmed;
        await _db.SaveChangesAsync();
        TempData["ok"] = $"Receipt confirmed for {o.FinishedGood?.Name}. Enjoy!";
        TempData["reviewPurchase"] = o.Id;   // the page opens the "how was it?" prompt
        return RedirectToAction(nameof(Index));
    }

    // ── Reviews: only a customer, only about their own finished order or collected pickup ──
    [HttpPost]
    public async Task<IActionResult> AddReview(int? purchaseId, int? pickupId, int rating, string? comment)
    {
        var me = User.UserId();
        var u = await _db.Users.FirstAsync(x => x.Id == me);
        if (string.IsNullOrWhiteSpace(comment) || comment.Trim().Length < 3)
        {
            TempData["err"] = "Please write a few words about your experience.";
            return RedirectToAction(nameof(Index));
        }

        string about;
        if (purchaseId != null)
        {
            var o = await _db.Purchases.Include(p => p.FinishedGood)
                .FirstOrDefaultAsync(p => p.Id == purchaseId && p.UserId == me && p.Status == OrderStatus.Confirmed);
            if (o == null || await _db.Reviews.AnyAsync(r => r.PurchaseId == o.Id)) { TempData["err"] = "You can review a received order once."; return RedirectToAction(nameof(Index)); }
            about = o.FinishedGood?.Name ?? "Order";
        }
        else if (pickupId != null)
        {
            var p = await _db.PickupRequests.Include(x => x.Material)
                .FirstOrDefaultAsync(x => x.Id == pickupId && x.UserId == me && x.Status == PickupStatus.Collected);
            if (p == null || await _db.Reviews.AnyAsync(r => r.PickupId == p.Id)) { TempData["err"] = "You can review a collected pickup once."; return RedirectToAction(nameof(Index)); }
            about = p.Material?.Name + " pickup";
        }
        else return RedirectToAction(nameof(Index));

        _db.Reviews.Add(new Review
        {
            AuthorName = u.FullName,
            RoleLabel = "Verified customer · " + about,
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment.Trim().Length > 400 ? comment.Trim()[..400] : comment.Trim(),
            UserId = me,
            PurchaseId = purchaseId,
            PickupId = purchaseId == null ? pickupId : null,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["ok"] = "Thank you for your review! ⭐";
        return RedirectToAction(nameof(Index));
    }

    // mode: Count (bottles x size), Weight (kg), Item (pick an everyday item, we know its typical weight)
    [HttpPost]
    public async Task<IActionResult> NewPickup(int materialId, string? mode, double? kg, int? count, double? liters, string? itemKey, int? itemCount, string? address)
    {
        var m = await _db.Materials.FindAsync(materialId);
        if (m == null) return NotFound();

        var me = User.UserId();
        var u = await _db.Users.FirstAsync(x => x.Id == me);
        var addr = string.IsNullOrWhiteSpace(address) ? u.Address : address.Trim();
        if (string.IsNullOrWhiteSpace(addr))
        {
            TempData["err"] = "Please add the pickup address first.";
            return RedirectToAction(nameof(Profile));
        }

        double est;
        string inputMode = "Weight", itemName = "";
        int? storedCount = null; double? storedLiters = null;

        if (mode == "Count")
        {
            if (m.KgPerLiter <= 0 || (count ?? 0) <= 0 || (liters ?? 0) <= 0)
            {
                TempData["err"] = "Count entry works for plastic bottles. Enter the bottle size and how many, or choose another way.";
                return RedirectToAction(nameof(Index));
            }
            inputMode = "Count";
            est = count!.Value * liters!.Value * m.KgPerLiter;
            storedCount = count; storedLiters = liters;
        }
        else if (mode == "Item")
        {
            var item = ItemCatalog.Find(itemKey);
            if (item == null || !string.Equals(item.Material, m.Name, StringComparison.OrdinalIgnoreCase) || (itemCount ?? 0) <= 0)
            {
                TempData["err"] = "Choose the item and how many of them you have.";
                return RedirectToAction(nameof(Index));
            }
            inputMode = "Item";
            itemName = item.Name;
            storedCount = itemCount;
            est = itemCount!.Value * item.Kg;
        }
        else
        {
            if ((kg ?? 0) <= 0) { TempData["err"] = "Enter a weight."; return RedirectToAction(nameof(Index)); }
            est = kg!.Value;
        }

        _db.PickupRequests.Add(new PickupRequest
        {
            UserId = me,
            MaterialId = m.Id,
            InputMode = inputMode,
            ItemName = itemName,
            Count = storedCount,
            BottleLiters = storedLiters,
            EstimatedKg = Math.Round(est, 3),
            Address = addr,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["ok"] = $"Request sent: about {Fmt.Kg(est)} = about {(int)(est * m.CoinsPerKg)} coins. A collector will weigh it and confirm the final amount.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ConvertVoucher(int vouchers)
    {
        var id = User.UserId();
        var u = await _db.Users.FirstAsync(x => x.Id == id);
        var need = vouchers * Rates.VoucherCoins;
        if (vouchers <= 0 || u.Coins < need) { TempData["err"] = "Not enough coins."; return RedirectToAction(nameof(Index)); }
        u.Coins -= need;
        u.Vouchers += vouchers;
        await _db.SaveChangesAsync();
        TempData["ok"] = $"Converted {need} coins into {vouchers} voucher(s).";
        return RedirectToAction(nameof(Index));
    }
}
