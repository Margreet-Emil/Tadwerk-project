using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

// The collector only handles material pickups. Finished goods are delivered by the Delivery role.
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
                .OrderBy(r => r.Id).ToListAsync()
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
}
