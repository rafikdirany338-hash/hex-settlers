using Microsoft.EntityFrameworkCore;

namespace HexSettlers.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<PendingRegistration> PendingRegistrations => Set<PendingRegistration>();
    public DbSet<PasswordResetRequest> PasswordResetRequests => Set<PasswordResetRequest>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<MatchRecord> MatchRecords => Set<MatchRecord>();
    public DbSet<UserMatchEntry> UserMatchEntries => Set<UserMatchEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.EmailHash).IsUnique();
        modelBuilder.Entity<User>()
            .HasIndex(u => u.UsernameHash).IsUnique();

        modelBuilder.Entity<PendingRegistration>()
            .HasIndex(p => p.EmailHash).IsUnique();
        modelBuilder.Entity<PendingRegistration>()
            .HasIndex(p => p.UsernameHash).IsUnique();

        modelBuilder.Entity<PasswordResetRequest>()
            .HasIndex(r => r.UserId).IsUnique();
        modelBuilder.Entity<PasswordResetRequest>()
            .HasIndex(r => r.EmailHash);
        modelBuilder.Entity<PasswordResetRequest>()
            .HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Friendship>()
            .HasIndex(f => new { f.RequesterId, f.AddresseeId }).IsUnique();
        modelBuilder.Entity<Friendship>()
            .HasOne<User>().WithMany().HasForeignKey(f => f.RequesterId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Friendship>()
            .HasOne<User>().WithMany().HasForeignKey(f => f.AddresseeId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserMatchEntry>()
            .HasIndex(e => new { e.UserId, e.FinishedAtUtc });
        modelBuilder.Entity<UserMatchEntry>()
            .HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}