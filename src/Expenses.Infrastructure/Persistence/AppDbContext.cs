using Expenses.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Expenses.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<StoreLocation> StoreLocations => Set<StoreLocation>();
    public DbSet<Cashier> Cashiers => Set<Cashier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptItem> ReceiptItems => Set<ReceiptItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.HasIndex(x => new { x.Name, x.Type }).IsUnique();
        });

        modelBuilder.Entity<Store>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<StoreLocation>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.HasOne(x => x.Store)
                .WithMany(s => s.Locations)
                .HasForeignKey(x => x.StoreId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Cashier>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        });

        modelBuilder.Entity<Product>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(300);
            builder.HasIndex(x => x.Sku).IsUnique(false);
            builder.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<Receipt>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.HasOne(x => x.Store)
                .WithMany()
                .HasForeignKey(x => x.StoreId);
            builder.HasOne(x => x.StoreLocation)
                .WithMany()
                .HasForeignKey(x => x.StoreLocationId);
            builder.HasOne(x => x.Cashier)
                .WithMany()
                .HasForeignKey(x => x.CashierId);
            builder.Property(x => x.Total).HasColumnType("numeric(18,2)");
        });

        modelBuilder.Entity<ReceiptItem>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Price).HasColumnType("numeric(18,2)");
            builder.HasOne(x => x.Receipt)
                .WithMany(r => r.Items)
                .HasForeignKey(x => x.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId);
        });
    }
}
