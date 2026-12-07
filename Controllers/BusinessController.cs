using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

[Authorize(Roles = Roles.Business)]
public class BusinessController : Controller
{
    private readonly AppDbContext _db;
    public BusinessController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var me = User.UserId();
        var vm = new BusinessVm
        {
            Materials = await _db.Materials.OrderBy(m => m.Name).ToListAsync(),
            Requests = await _db.BusinessRequests.Include(r => r.Material).Where(r => r.BusinessId == me).OrderByDescending(r => r.Id).ToListAsync(),
            Shipments = await _db.Shipments.Include(s => s.FinishedGood).Where(s => s.BusinessId == me).OrderByDescending(s => s.Id).ToListAsync(),
            Goods = await _db.FinishedGoods.OrderBy(g => g.Name).ToListAsync()
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> CheckStock(int materialId, double quantity, string? unit)
    {
        var m = await _db.Materials.FindAsync(materialId);
        if (m == null || quantity <= 0) return Json(new { ok = false });
        var kg = unit == "ton" ? quantity * 1000 : quantity;
        return Json(new
        {
            ok = true,
            materialName = m.Name,
            requestedKg = kg,
            stockKg = m.StockKg,
            sufficient = m.StockKg >= kg,
            hasPartial = m.StockKg > 0 && m.StockKg < kg,
            empty = m.StockKg <= 0
        });
    }

    [HttpPost]
    public async Task<IActionResult> NewRequest(int materialId, double quantity, string? unit, bool acceptPartial = false)
    {
        var m = await _db.Materials.FindAsync(materialId);
        if (m == null || quantity <= 0) { TempData["err"] = "Choose a material and a quantity."; return RedirectToAction(nameof(Index)); }

        var kg = unit == "ton" ? quantity * 1000 : quantity;

        // If stock is insufficient and factory hasn't confirmed acceptance via modal, block submission
        if (m.StockKg < kg && !acceptPartial)
        {
            TempData["err"] = "Please use the request form — the system will check the stock for you.";
            return RedirectToAction(nameof(Index));
        }

        var r = new BusinessRequest { BusinessId = User.UserId(), MaterialId = m.Id, RequestedKg = kg, UnitPrice = Rates.PricePerKg(m.Name), CreatedAt = DateTime.UtcNow };

        if (m.StockKg >= kg)
        {
            r.Status = BizStatus.Pending;
            TempData["ok"] = $"Request sent to the admin. Total: {kg * r.UnitPrice:N0} EGP, paid in cash on delivery.";
        }
        else if (acceptPartial && m.StockKg > 0)
        {
            // Factory accepted the partial quantity — go directly to Pending with offered amount
            r.RequestedKg = m.StockKg;
            r.OfferedKg = m.StockKg;
            r.Status = BizStatus.Pending;
            TempData["ok"] = $"You accepted {Fmt.Kg(m.StockKg)} of {m.Name}. The admin will confirm it.";
        }
        else
        {
            r.Status = BizStatus.Waiting;
            r.OfferedKg = 0;
            TempData["ok"] = $"{m.Name} is not available right now. Your request is on the waiting list.";
        }
        _db.BusinessRequests.Add(r);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Respond(int id, bool accept)
    {
        var me = User.UserId();
        var r = await _db.BusinessRequests.FirstOrDefaultAsync(x => x.Id == id && x.BusinessId == me && x.Status == BizStatus.PartialOffer);
        if (r == null) return RedirectToAction(nameof(Index));
        if (accept)
        {
            r.RequestedKg = r.OfferedKg ?? r.RequestedKg;
            r.Status = BizStatus.Pending;
            TempData["ok"] = $"You accepted {Fmt.Kg(r.RequestedKg)}. The admin will confirm it.";
        }
        else
        {
            r.Status = BizStatus.Declined;
            TempData["ok"] = "You declined the partial offer.";
        }
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SendGoods(int goodId, int quantity)
    {
        if (quantity <= 0 || !await _db.FinishedGoods.AnyAsync(g => g.Id == goodId))
        {
            TempData["err"] = "Choose a product and a quantity.";
            return RedirectToAction(nameof(Index));
        }
        _db.Shipments.Add(new Shipment { BusinessId = User.UserId(), FinishedGoodId = goodId, Quantity = quantity, CreatedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();
        TempData["ok"] = "Finished goods sent. They appear in the shop after the admin receives them.";
        return RedirectToAction(nameof(Index));
    }
}
