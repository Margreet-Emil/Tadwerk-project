using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tadweerk.Data;
using Tadweerk.Models;

namespace Tadweerk.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(new HomeVm
        {
            Goods = await _db.FinishedGoods.OrderBy(g => g.Name).Take(6).ToListAsync(),
            Reviews = await _db.Reviews.OrderByDescending(r => r.Id).Take(6).ToListAsync(),
            TotalKg = await _db.PickupRequests.Where(r => r.Status == PickupStatus.Collected).SumAsync(r => r.ActualKg ?? 0),
            Recyclers = await _db.Users.CountAsync(u => u.Role == Roles.Customer && u.Email != "guest@tadweerk.local"),
            GoodsDelivered = await _db.Purchases.CountAsync(p => p.Status == OrderStatus.Delivered || p.Status == OrderStatus.Confirmed),
            Pickups = await _db.PickupRequests.CountAsync(r => r.Status == PickupStatus.Collected)
        });

    public async Task<IActionResult> About() =>
        View(new AboutVm
        {
            TotalKg = await _db.PickupRequests.Where(r => r.Status == PickupStatus.Collected).SumAsync(r => r.ActualKg ?? 0),
            Recyclers = await _db.Users.CountAsync(u => u.Role == Roles.Customer && u.Email != "guest@tadweerk.local"),
            GoodsDelivered = await _db.Purchases.CountAsync(p => p.Status == OrderStatus.Delivered || p.Status == OrderStatus.Confirmed),
            Pickups = await _db.PickupRequests.CountAsync(r => r.Status == PickupStatus.Collected)
        });
}
