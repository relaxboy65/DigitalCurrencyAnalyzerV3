using DigitalCurrencyAnalyzerV3.Models;
using Microsoft.EntityFrameworkCore;

namespace DigitalCurrencyAnalyzerV3.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Symbol> Symbols => Set<Symbol>();
    public DbSet<PaymentReceipt> PaymentReceipts => Set<PaymentReceipt>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Users
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.Property(p => p.FirstName).HasMaxLength(100).IsRequired();
            e.Property(p => p.LastName).HasMaxLength(100).IsRequired();
            e.Property(p => p.Mobile).HasMaxLength(20).IsRequired();
            e.Property(p => p.Email).HasMaxLength(256).IsRequired();
            e.Property(p => p.Username).HasMaxLength(100).IsRequired();
            e.Property(p => p.PasswordHash).HasMaxLength(256).IsRequired();
            e.Property(p => p.Role).HasMaxLength(20).IsRequired();
            // ❌ این خط رو باید حذف کنی چون SubscriptionType دیگه در User نیست
            // e.Property(p => p.SubscriptionType).HasMaxLength(50).IsRequired();
            e.HasIndex(p => p.Username).IsUnique();
            e.HasIndex(p => p.Email).IsUnique();
        });

        // Symbols
        modelBuilder.Entity<Symbol>(e =>
        {
            e.ToTable("Symbols");
            e.Property(p => p.SymbolCode).HasMaxLength(50).IsRequired();
            e.Property(p => p.DisplayName).HasMaxLength(100);
            e.HasIndex(p => p.SymbolCode).IsUnique();
        });

        // PaymentReceipts
        modelBuilder.Entity<PaymentReceipt>(e =>
        {
            e.ToTable("PaymentReceipts");
            e.Property(p => p.Username).HasMaxLength(100).IsRequired();
            e.Property(p => p.FilePath).HasMaxLength(500).IsRequired();
            e.Property(p => p.AdminNote).HasMaxLength(500);
            e.HasIndex(p => p.Username);
        });

        // Subscriptions
        modelBuilder.Entity<Subscription>(e =>
        {
            e.ToTable("Subscriptions");
            e.Property(p => p.Type).HasMaxLength(50).IsRequired();
            e.Property(p => p.StartDate).IsRequired();
            e.Property(p => p.EndDate).IsRequired();
            e.Property(p => p.Days).IsRequired();

            e.HasOne(p => p.User)
             .WithMany() // یا WithMany(u => u.Subscriptions) اگر در User لیست تعریف کردی
             .HasForeignKey(p => p.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

    }
}
