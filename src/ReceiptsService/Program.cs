using System.Text.Json.Serialization;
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

// Db
builder.Services.AddDbContext<ReceiptsDbContext>(opt =>
{
    var cs = builder.Configuration.GetConnectionString("ReceiptsDb") ?? builder.Configuration["ConnectionStrings:ReceiptsDb"];
    opt.UseNpgsql(cs);
});

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

// Ensure DB
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReceiptsDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api/receipts")
    .WithTags("Receipts")
    .RequireAuthorization()
    .MapReceiptsEndpoints();

app.Run();

// Receipt domain for MVP
public class Receipt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string StoreName { get; set; }
    public string? StoreAddress { get; set; }
    public string? CashierName { get; set; }
    public DateTimeOffset PurchaseDate { get; set; }
    public decimal Total { get; set; }
    public List<ReceiptItem> Items { get; set; } = new();
    public string? RawJson { get; set; }
}

public class ReceiptItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReceiptId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Quantity { get; set; }
    public decimal Sum { get; set; }
    public Guid? ProductId { get; set; } // optional link to Catalog.Product
    public string? ProductCategoryName { get; set; } // denormalized category resolved at import time if available
}

public class ReceiptsDbContext(DbContextOptions<ReceiptsDbContext> options) : DbContext(options)
{
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptItem> ReceiptItems => Set<ReceiptItem>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Receipt>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.StoreName).IsRequired();
            b.Property(x => x.Total).HasColumnType("numeric(18,2)");
            b.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.ReceiptId);
        });
        modelBuilder.Entity<ReceiptItem>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Price).HasColumnType("numeric(18,2)");
            b.Property(x => x.Quantity).HasColumnType("numeric(18,3)");
            b.Property(x => x.Sum).HasColumnType("numeric(18,2)");
        });
    }
}

public record ImportReceiptRequest(string RawJson);

public static class ReceiptsEndpoints
{
    public static RouteGroupBuilder MapReceiptsEndpoints(this RouteGroupBuilder group)
    {
        // List receipts with store category (resolved via denormalized ProductCategoryName for now)
        group.MapGet("/", async (ReceiptsDbContext db) =>
        {
            var list = await db.Receipts
                .OrderByDescending(r => r.PurchaseDate)
                .Select(r => new
                {
                    r.Id,
                    r.StoreName,
                    r.PurchaseDate,
                    r.Total,
                    StoreCategory = db.ReceiptItems
                        .Where(i => i.ReceiptId == r.Id && i.ProductCategoryName != null)
                        .Select(i => i.ProductCategoryName!)
                        .FirstOrDefault()
                })
                .ToListAsync();
            return Results.Ok(list);
        });

        // Get a single receipt with items and categories (fallback to store category if item missing category handled by client using StoreCategory)
        group.MapGet("/{id:guid}", async (Guid id, ReceiptsDbContext db) =>
        {
            var receipt = await db.Receipts.Include(r => r.Items).FirstOrDefaultAsync(r => r.Id == id);
            return receipt is null ? Results.NotFound() : Results.Ok(receipt);
        });

        // Import FFD JSON
        group.MapPost("/import", async (ImportReceiptRequest req, ReceiptsDbContext db) =>
        {
            // Basic parse based on FFD structure
            using var doc = System.Text.Json.JsonDocument.Parse(req.RawJson);
            var root = doc.RootElement;
            var ticket = root.GetProperty("ticket");
            var document = ticket.GetProperty("document");
            var receiptJson = document.EnumerateObject().First().Value.GetProperty("receipt");

            var storeName = receiptJson.TryGetProperty("user", out var userProp) ? userProp.GetString() ?? "" : "";
            var address = receiptJson.TryGetProperty("retailPlaceAddress", out var addrProp) ? addrProp.GetString() : null;
            var cashier = receiptJson.TryGetProperty("operator", out var operProp) ? operProp.GetString() : null;
            var dateTime = receiptJson.TryGetProperty("dateTime", out var dtProp) ? DateTimeOffset.FromUnixTimeSeconds(dtProp.GetInt64()) : DateTimeOffset.UtcNow;
            var totalSum = receiptJson.TryGetProperty("totalSum", out var totalProp) ? totalProp.GetDecimal() / 100m : 0m;

            var receipt = new Receipt
            {
                StoreName = storeName,
                StoreAddress = address,
                CashierName = cashier,
                PurchaseDate = dateTime,
                Total = totalSum,
                RawJson = req.RawJson
            };

            if (receiptJson.TryGetProperty("items", out var itemsProp))
            {
                foreach (var item in itemsProp.EnumerateArray())
                {
                    var name = item.TryGetProperty("name", out var nameProp) ? nameProp.GetString() ?? string.Empty : string.Empty;
                    var price = item.TryGetProperty("price", out var priceProp) ? priceProp.GetDecimal() / 100m : 0m;
                    var quantity = item.TryGetProperty("quantity", out var qtyProp) ? qtyProp.GetDecimal() : 0m;
                    var sum = item.TryGetProperty("sum", out var sumProp) ? sumProp.GetDecimal() / 100m : 0m;
                    receipt.Items.Add(new ReceiptItem
                    {
                        ProductName = name,
                        Price = price,
                        Quantity = quantity,
                        Sum = sum,
                        ProductCategoryName = null // can be enriched by matching to Catalog later
                    });
                }
            }

            db.Receipts.Add(receipt);
            await db.SaveChangesAsync();
            return Results.Created($"/api/receipts/{receipt.Id}", receipt);
        });

        // Basic CRUD if needed
        group.MapDelete("/{id:guid}", async (Guid id, ReceiptsDbContext db) =>
        {
            var r = await db.Receipts.FindAsync(id);
            if (r is null) return Results.NotFound();
            db.Receipts.Remove(r);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        return group;
    }
}
