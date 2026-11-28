using Microsoft.EntityFrameworkCore;
using PlacementDashboard.Models;

namespace PlacementDashboard.Data;

public class PlacementDb : DbContext
{
    public PlacementDb(DbContextOptions<PlacementDb> options) : base(options) { }

    public DbSet<Placement> Placements => Set<Placement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Placement>()
            .HasIndex(p => p.EnrollmentNo)
            .IsUnique();
    }
}
