using BookKit.Models;
using Microsoft.EntityFrameworkCore;

namespace BookKit.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<StaffMember> Staff => Set<StaffMember>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Service)
            .WithMany(s => s.Bookings)
            .HasForeignKey(b => b.ServiceId)
            .OnDelete(DeleteBehavior.Restrict); // keep history when a service is retired

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Staff)
            .WithMany(s => s.Bookings)
            .HasForeignKey(b => b.StaffMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Booking>()
            .HasIndex(b => new { b.StaffMemberId, b.StartUtc });

        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.Status);
    }
}
