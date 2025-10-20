using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Auth
var keycloakAuthority = builder.Configuration["Auth:Authority"];
var keycloakAudience = builder.Configuration["Auth:Audience"];
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = keycloakAuthority;
        options.Audience = keycloakAudience;
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
        };
    });

// Db (reads from ReceiptsService database for MVP; in real microservices, use CQRS/Kafka)
builder.Services.AddDbContext<StatsDbContext>(opt =>
{
    var cs = builder.Configuration.GetConnectionString("StatsDb") ?? builder.Configuration["ConnectionStrings:StatsDb"];
    opt.UseNpgsql(cs);
});

var app = builder.Build();

// Ensure DB (no schema changes, just for connection validation)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StatsDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api/stats").WithTags("Stats").RequireAuthorization().MapStatsEndpoints();

app.Run();

// Simple read models mirroring ReceiptsService
public class Receipt
{
    public Guid Id { get; set; }
    public DateTimeOffset PurchaseDate { get; set; }
    public decimal Total { get; set; }
    public ICollection<ReceiptItem> Items { get; set; } = new List<ReceiptItem>();
}

public class ReceiptItem
{
    public Guid Id { get; set; }
    public Guid ReceiptId { get; set; }
    public decimal Sum { get; set; }
    public string? ProductCategoryName { get; set; }
}

public class StatsDbContext(DbContextOptions<StatsDbContext> options) : DbContext(options)
{
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptItem> ReceiptItems => Set<ReceiptItem>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Receipt>().HasMany(r => r.Items).WithOne().HasForeignKey(i => i.ReceiptId);
    }
}

public static class StatsEndpoints
{
    public static RouteGroupBuilder MapStatsEndpoints(this RouteGroupBuilder group)
    {
        // Daily totals for line chart: last N days (default 30)
        group.MapGet("/daily", async (int? days, StatsDbContext db) =>
        {
            int window = Math.Clamp(days ?? 30, 1, 365);
            var since = DateTimeOffset.UtcNow.Date.AddDays(-window + 1);
            var q = await db.Receipts
                .Where(r => r.PurchaseDate >= since)
                .GroupBy(r => r.PurchaseDate.Date)
                .Select(g => new { Date = g.Key, Total = g.Sum(x => x.Total) })
                .OrderBy(x => x.Date)
                .ToListAsync();
            return Results.Ok(q);
        });

        // Average daily by month for bar chart (current year)
        group.MapGet("/monthly-average", async (StatsDbContext db) =>
        {
            var year = DateTimeOffset.UtcNow.Year;
            var q = await db.Receipts
                .Where(r => r.PurchaseDate.Year == year)
                .GroupBy(r => new { r.PurchaseDate.Year, r.PurchaseDate.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    AverageDaily = g.Sum(x => x.Total) / DateTime.DaysInMonth(g.Key.Year, g.Key.Month)
                })
                .OrderBy(x => x.Month)
                .ToListAsync();
            return Results.Ok(q);
        });

        // Category percentage split for current month
        group.MapGet("/current-month-categories", async (StatsDbContext db) =>
        {
            var now = DateTimeOffset.UtcNow;
            var start = new DateTimeOffset(new DateTime(now.Year, now.Month, 1), TimeSpan.Zero);
            var end = start.AddMonths(1);
            var totals = await db.ReceiptItems
                .Where(i => db.Receipts.Where(r => r.PurchaseDate >= start && r.PurchaseDate < end)
                    .Select(r => r.Id).Contains(i.ReceiptId))
                .GroupBy(i => i.ProductCategoryName ?? "Uncategorized")
                .Select(g => new { Category = g.Key, Sum = g.Sum(x => x.Sum) })
                .ToListAsync();
            var total = totals.Sum(x => x.Sum);
            var result = totals.Select(x => new { x.Category, Percent = total == 0 ? 0 : Math.Round((double)(x.Sum / total) * 100, 2) });
            return Results.Ok(result);
        });

        return group;
    }
}
