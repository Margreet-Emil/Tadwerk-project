using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

// Delivery person: takes finished-goods orders the admin assigned, delivers them, customer confirms receipt.
[Authorize(Roles = Roles.Delivery)]
public class DeliveryController : Controller
{
    private readonly AppDbContext _db;
    public DeliveryController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var me = User.UserId();
        var mine = _db.Purchases.Include(p => p.User).Include(p => p.FinishedGood).Where(p => p.DeliveryId == me);
        var vm = new DeliveryVm
        {
            ToStart = await mine.Where(p => p.Status == OrderStatus.Assigned).OrderBy(p => p.Id).ToListAsync(),
            OnTheWay = await mine.Where(p => p.Status == OrderStatus.OutForDelivery).OrderBy(p => p.Id).ToListAsync(),
            Done = await mine.Where(p => p.Status == OrderStatus.Delivered || p.Status == OrderStatus.Confirmed)
                .OrderByDescending(p => p.Id).Take(10).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Start(int id)
    {
        var me = User.UserId();
        var o = await _db.Purchases.Include(x => x.FinishedGood)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeliveryId == me && x.Status == OrderStatus.Assigned);
        if (o == null) return RedirectToAction(nameof(Index));
        o.Status = OrderStatus.OutForDelivery;
        await _db.SaveChangesAsync();
        TempData["ok"] = $"{o.FinishedGood?.Name} is out for delivery.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Deliver(int id)
    {
        var me = User.UserId();
        var o = await _db.Purchases.Include(x => x.User).Include(x => x.FinishedGood)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeliveryId == me && x.Status == OrderStatus.OutForDelivery);
        if (o == null) return RedirectToAction(nameof(Index));
        o.Status = OrderStatus.Delivered;
        await _db.SaveChangesAsync();
        TempData["ok"] = $"Delivered {o.FinishedGood?.Name} to {o.CustomerName}. Waiting for the customer to confirm.";
        return RedirectToAction(nameof(Index));
    }

    // Customer was not there / refused: the order goes back to the admin to assign again.
    [HttpPost]
    public async Task<IActionResult> Failed(int id)
    {
        var me = User.UserId();
        var o = await _db.Purchases.Include(x => x.FinishedGood)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeliveryId == me && (x.Status == OrderStatus.Assigned || x.Status == OrderStatus.OutForDelivery));
        if (o == null) return RedirectToAction(nameof(Index));
        o.Status = OrderStatus.Pending;
        o.DeliveryId = null;
        await _db.SaveChangesAsync();
        TempData["ok"] = $"{o.FinishedGood?.Name} was sent back to the admin to be assigned again.";
        return RedirectToAction(nameof(Index));
    }
}
