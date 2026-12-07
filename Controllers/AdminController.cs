using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<AppUser> _hasher;
    public AdminController(AppDbContext db, IPasswordHasher<AppUser> hasher) { _db = db; _hasher = hasher; }

    public async Task<IActionResult> Index()
    {
        var vm = new AdminVm
        {
            Pickups = await _db.PickupRequests.Include(r => r.User).Include(r => r.Material).Include(r => r.Collector).OrderByDescending(r => r.Id).Take(50).ToListAsync(),
            Customers = await _db.Users.Where(u => u.Role == Roles.Customer).OrderBy(u => u.FullName).ToListAsync(),
            Collectors = await _db.Users.Where(u => u.Role == Roles.Collector).OrderBy(u => u.FullName).ToListAsync(),
            DeliveryStaff = await _db.Users.Where(u => u.Role == Roles.Delivery).OrderBy(u => u.FullName).ToListAsync(),
            Businesses = await _db.Users.Where(u => u.Role == Roles.Business).OrderBy(u => u.FullName).ToListAsync(),
            BizRequests = await _db.BusinessRequests.Include(r => r.Business).Include(r => r.Material).Include(r => r.Delivery).OrderByDescending(r => r.Id).Take(50).ToListAsync(),
            Shipments = await _db.Shipments.Include(s => s.Business).Include(s => s.FinishedGood).OrderByDescending(s => s.Id).Take(30).ToListAsync(),
            Materials = await _db.Materials.OrderBy(m => m.Name).ToListAsync(),
            Orders = await _db.Purchases.Include(p => p.User).Include(p => p.FinishedGood).Include(p => p.Delivery).OrderByDescending(p => p.Id).Take(50).ToListAsync()
        };
        vm.FactoryRevenue = (await _db.BusinessRequests.Where(r => r.PaidAt != null).ToListAsync()).Sum(r => r.TotalPrice);
        vm.ShopRevenue = await _db.Purchases
            .Where(p => p.PaidWith == "Cash" && (p.Status == OrderStatus.Delivered || p.Status == OrderStatus.Confirmed))
            .SumAsync(p => p.Amount);
        return View(vm);
    }

    public async Task<IActionResult> UserDetails(int id)
    {
        var u = await _db.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (u == null) return NotFound();

        var vm = new AdminUserDetailsVm { User = u };
        if (u.Role == Roles.Customer)
        {
            vm.Pickups = await _db.PickupRequests.Include(r => r.Material).Include(r => r.Collector)
                .Where(r => r.UserId == id).OrderByDescending(r => r.Id).ToListAsync();
            vm.Orders = await _db.Purchases.Include(p => p.FinishedGood).Include(p => p.Delivery)
                .Where(p => p.UserId == id).OrderByDescending(p => p.Id).ToListAsync();
        }
        else if (u.Role == Roles.Collector)
        {
            vm.Pickups = await _db.PickupRequests.Include(r => r.User).Include(r => r.Material)
                .Where(r => r.CollectorId == id).OrderByDescending(r => r.Id).ToListAsync();
            vm.BizRequests = await _db.BusinessRequests.Include(r => r.Material).Include(r => r.Business)
                .Where(r => r.DeliveryId == id).OrderByDescending(r => r.Id).ToListAsync();
        }
        else if (u.Role == Roles.Delivery)
        {
            vm.Orders = await _db.Purchases.Include(p => p.User).Include(p => p.FinishedGood)
                .Where(p => p.DeliveryId == id).OrderByDescending(p => p.Id).ToListAsync();
        }
        else if (u.Role == Roles.Business)
        {
            vm.BizRequests = await _db.BusinessRequests.Include(r => r.Material)
                .Where(r => r.BusinessId == id).OrderByDescending(r => r.Id).ToListAsync();
            vm.Shipments = await _db.Shipments.Include(s => s.FinishedGood)
                .Where(s => s.BusinessId == id).OrderByDescending(s => s.Id).ToListAsync();
        }
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> AssignOrder(int id, int deliveryId)
    {
        var o = await _db.Purchases.Include(x => x.FinishedGood).FirstOrDefaultAsync(x => x.Id == id && x.Status == OrderStatus.Pending);
        if (o == null) return RedirectToAction(nameof(Index));
        if (!await _db.Users.AnyAsync(x => x.Id == deliveryId && x.Role == Roles.Delivery))
        {
            TempData["err"] = "Choose a delivery person. Add one below if the list is empty.";
            return RedirectToAction(nameof(Index));
        }
        o.Status = OrderStatus.Assigned;
        o.DeliveryId = deliveryId;
        await _db.SaveChangesAsync();
        TempData["ok"] = $"Order for {o.FinishedGood?.Name} assigned to the delivery person.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> CancelOrder(int id)
    {
        var o = await _db.Purchases.Include(x => x.User).Include(x => x.FinishedGood)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == OrderStatus.Pending);
        if (o == null) return RedirectToAction(nameof(Index));
        o.Status = OrderStatus.Cancelled;
        if (o.FinishedGood != null) o.FinishedGood.Stock += o.Quantity;
        if (o.User != null && o.PaidWith != "Cash")
        {
            if (o.PaidWith == "Vouchers") o.User.Vouchers += o.Amount;
            else o.User.Coins += o.Amount;
        }
        await _db.SaveChangesAsync();
        TempData["ok"] = "Order cancelled and refunded to customer.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ApprovePickup(int id, int collectorId)
    {
        var r = await _db.PickupRequests.FirstOrDefaultAsync(x => x.Id == id && x.Status == PickupStatus.Pending);
        if (r == null) return RedirectToAction(nameof(Index));
        r.Status = PickupStatus.Approved;
        r.CollectorId = collectorId;
        await _db.SaveChangesAsync();
        TempData["ok"] = "Pickup approved and assigned to the collector.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RejectPickup(int id)
    {
        var r = await _db.PickupRequests.FirstOrDefaultAsync(x => x.Id == id && x.Status == PickupStatus.Pending);
        if (r != null) { r.Status = PickupStatus.Rejected; await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ApproveBusiness(int id, int collectorId)
    {
        var r = await _db.BusinessRequests.Include(x => x.Material).FirstOrDefaultAsync(x => x.Id == id && x.Status == BizStatus.Pending);
        if (r == null) return RedirectToAction(nameof(Index));
        if (r.Material!.StockKg < r.RequestedKg)
        {
            TempData["err"] = $"Only {Fmt.Kg(r.Material.StockKg)} of {r.Material.Name} is in stock now. Not enough for this request.";
            return RedirectToAction(nameof(Index));
        }
        if (!await _db.Users.AnyAsync(x => x.Id == collectorId && x.Role == Roles.Collector))
        {
            TempData["err"] = "Choose a collector.";
            return RedirectToAction(nameof(Index));
        }
        r.Material.StockKg -= r.RequestedKg;
        r.Status = BizStatus.Assigned;
        r.DeliveryId = collectorId;   // the collector who takes it to the factory
        await _db.SaveChangesAsync();
        TempData["ok"] = $"Approved. {Fmt.Kg(r.RequestedKg)} of {r.Material.Name} assigned to the collector. Cash to collect: {r.TotalPrice:N0} EGP.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RejectBusiness(int id)
    {
        var r = await _db.BusinessRequests.FirstOrDefaultAsync(x => x.Id == id && x.Status == BizStatus.Pending);
        if (r != null) { r.Status = BizStatus.Rejected; await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ReceiveShipment(int id)
    {
        var s = await _db.Shipments.Include(x => x.FinishedGood).FirstOrDefaultAsync(x => x.Id == id && !x.Received);
        if (s == null) return RedirectToAction(nameof(Index));
        s.Received = true;
        s.FinishedGood!.Stock += s.Quantity;
        await _db.SaveChangesAsync();
        TempData["ok"] = $"{s.Quantity} x {s.FinishedGood.Name} added to the shop.";
        return RedirectToAction(nameof(Index));
    }

    // The admin creates staff accounts. Collectors and delivery people cannot register themselves.
    [HttpPost]
    public async Task<IActionResult> AddStaff(string? fullName, string? email, string? password, string? role)
    {
        var e = (email ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(e) || (password ?? "").Length < 6 || (role != Roles.Collector && role != Roles.Delivery))
        {
            TempData["err"] = "Enter name, email, a password of 6+ characters and choose Collector or Delivery.";
            return RedirectToAction(nameof(Index));
        }
        if (await _db.Users.AnyAsync(x => x.Email == e)) { TempData["err"] = "This email is already used."; return RedirectToAction(nameof(Index)); }
        var u = new AppUser { FullName = fullName.Trim(), Email = e, Role = role! };
        u.PasswordHash = _hasher.HashPassword(u, password!);
        _db.Users.Add(u);
        await _db.SaveChangesAsync();
        TempData["ok"] = $"{role} account created for {u.FullName}.";
        return RedirectToAction(nameof(Index));
    }
}
