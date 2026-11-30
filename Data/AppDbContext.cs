using Microsoft.EntityFrameworkCore;
using Tadweerk.Models;

namespace Tadweerk.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<PickupRequest> PickupRequests => Set<PickupRequest>();
    public DbSet<BusinessRequest> BusinessRequests => Set<BusinessRequest>();
    public DbSet<FinishedGood> FinishedGoods => Set<FinishedGood>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
