using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

// The collector handles material pickups and factory deliveries. Shop orders are delivered by the Delivery role.
[Authorize(Roles = Roles.Collector)]
public class CollectorController : Controller
{
    private readonly AppDbContext _db;
    public CollectorController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var me = User.UserId();
        var vm = new CollectorVm
        {
            Pickups = await _db.PickupRequests.Include(r => r.User).Include(r => r.Material)
                .Where(r => r.CollectorId == me && r.Status == PickupStatus.Approved)
                .OrderBy(r => r.Id).ToListAsync(),
            FactoryJobs = await _db.BusinessRequests.Include(r => r.Business).Include(r => r.Material)
                .Where(r => r.DeliveryId == me).OrderByDescending(r => r.Id).Take(20).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Confirm(int id, double actualKg)
    {
        var me = User.UserId();
        var r = await _db.PickupRequests.Include(x => x.User).Include(x => x.Material)
            .FirstOrDefaultAsync(x => x.Id == id && x.CollectorId == me && x.Status == PickupStatus.Approved);
        if (r == null || actualKg <= 0) { TempData["err"] = "Enter the weight you collected."; return RedirectToAction(nameof(Index)); }

        var coins = (int)(actualKg * r.Material!.CoinsPerKg);
        r.ActualKg = actualKg;
        r.CoinsAwarded = coins;
        r.Status = PickupStatus.Collected;
        r.User!.Coins += coins;
        r.Material.StockKg += actualKg;
        await _db.SaveChangesAsync();
        TempData["ok"] = $"Confirmed {Fmt.Kg(actualKg)}. {r.User.FullName} received {coins} coins and the stock went up.";
        return RedirectToAction(nameof(Index));
    }

    // Factory trip: Assigned -> PickedUp -> Arrived -> Delivered (cash paid)
    [HttpPost]
    public async Task<IActionResult> FactoryNext(int id, BizStatus from)
    {
        var me = User.UserId();
        var r = await _db.BusinessRequests.FirstOrDefaultAsync(x => x.Id == id && x.DeliveryId == me && x.Status == from);
        if (r == null) return RedirectToAction(nameof(Index));
        if (from == BizStatus.Assigned) r.Status = BizStatus.PickedUp;
        else if (from == BizStatus.PickedUp) r.Status = BizStatus.Arrived;
        else if (from == BizStatus.Arrived) { r.Status = BizStatus.Delivered; r.PaidAt = DateTime.UtcNow; }
        else return RedirectToAction(nameof(Index));
        await _db.SaveChangesAsync();
        TempData["ok"] = "Factory delivery updated.";
        return RedirectToAction(nameof(Index));
    }

    // Factory trip failed: materials go back to stock and the admin approves again.
    [HttpPost]
    public async Task<IActionResult> FactoryFailed(int id)
    {
        var me = User.UserId();
        var r = await _db.BusinessRequests.Include(x => x.Material).FirstOrDefaultAsync(x => x.Id == id && x.DeliveryId == me
            && (x.Status == BizStatus.Assigned || x.Status == BizStatus.PickedUp || x.Status == BizStatus.Arrived));
        if (r == null) return RedirectToAction(nameof(Index));
        r.Material!.StockKg += r.RequestedKg;
        r.Status = BizStatus.Pending;
        r.DeliveryId = null;
        await _db.SaveChangesAsync();
        TempData["ok"] = "Sent back to the admin.";
        return RedirectToAction(nameof(Index));
    }
}
