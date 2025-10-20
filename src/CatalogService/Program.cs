using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SharedKernel;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Auth (Keycloak JWT)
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
builder.Services.AddDbContext<CatalogDbContext>(opt =>
{
    var cs = builder.Configuration.GetConnectionString("CatalogDb") ?? builder.Configuration["ConnectionStrings:CatalogDb"];
    opt.UseNpgsql(cs);
});

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

// Migrations/Ensure DB
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

// Catalog endpoints
app.MapGroup("/api/catalog")
    .WithTags("Catalog")
    .RequireAuthorization()
    .MapCatalogEndpoints();

app.Run();

// Domain models and DbContext in same file for MVP brevity
public enum CategoryType
{
    Store = 1,
    Product = 2
}

public class Category : Entity
{
    public required string Name { get; set; }
    public CategoryType Type { get; set; }
}

public class Store : Entity
{
    public required string Name { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
}

public class Product : Entity
{
    public required string Name { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
}

public class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("uuid-ossp");

        modelBuilder.Entity<Category>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired();
            b.HasIndex(x => new { x.Name, x.Type }).IsUnique();
        });

        modelBuilder.Entity<Store>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired();
            b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<Product>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired();
            b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        });
    }
}

public static class CatalogEndpoints
{
    public static RouteGroupBuilder MapCatalogEndpoints(this RouteGroupBuilder group)
    {
        // Category CRUD (both store and product categories)
        group.MapGet("/categories", async (CatalogDbContext db) =>
            await db.Categories.AsNoTracking().ToListAsync());

        group.MapGet("/categories/{id:guid}", async (Guid id, CatalogDbContext db) =>
            await db.Categories.FindAsync(id) is { } c ? Results.Ok(c) : Results.NotFound());

        group.MapPost("/categories", async (Category c, CatalogDbContext db) =>
        {
            db.Categories.Add(c);
            await db.SaveChangesAsync();
            return Results.Created($"/api/catalog/categories/{c.Id}", c);
        });

        group.MapPut("/categories/{id:guid}", async (Guid id, Category input, CatalogDbContext db) =>
        {
            var c = await db.Categories.FindAsync(id);
            if (c is null) return Results.NotFound();
            c.Name = input.Name;
            c.Type = input.Type;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        group.MapDelete("/categories/{id:guid}", async (Guid id, CatalogDbContext db) =>
        {
            var c = await db.Categories.FindAsync(id);
            if (c is null) return Results.NotFound();
            db.Categories.Remove(c);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // Store CRUD with category assignment
        group.MapGet("/stores", async (CatalogDbContext db) =>
            await db.Stores.Include(s => s.Category).AsNoTracking().ToListAsync());

        group.MapGet("/stores/{id:guid}", async (Guid id, CatalogDbContext db) =>
            await db.Stores.Include(s => s.Category).FirstOrDefaultAsync(s => s.Id == id)
                is { } s ? Results.Ok(s) : Results.NotFound());

        group.MapPost("/stores", async (Store s, CatalogDbContext db) =>
        {
            db.Stores.Add(s);
            await db.SaveChangesAsync();
            return Results.Created($"/api/catalog/stores/{s.Id}", s);
        });

        group.MapPut("/stores/{id:guid}", async (Guid id, Store input, CatalogDbContext db) =>
        {
            var s = await db.Stores.FindAsync(id);
            if (s is null) return Results.NotFound();
            s.Name = input.Name;
            s.CategoryId = input.CategoryId;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        group.MapDelete("/stores/{id:guid}", async (Guid id, CatalogDbContext db) =>
        {
            var s = await db.Stores.FindAsync(id);
            if (s is null) return Results.NotFound();
            db.Stores.Remove(s);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // Product CRUD: if Product.CategoryId is null, UI can display Store category (handled in Receipts/Stats queries)
        group.MapGet("/products", async (CatalogDbContext db) =>
            await db.Products.Include(p => p.Category).AsNoTracking().ToListAsync());

        group.MapGet("/products/{id:guid}", async (Guid id, CatalogDbContext db) =>
            await db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id)
                is { } p ? Results.Ok(p) : Results.NotFound());

        group.MapPost("/products", async (Product p, CatalogDbContext db) =>
        {
            db.Products.Add(p);
            await db.SaveChangesAsync();
            return Results.Created($"/api/catalog/products/{p.Id}", p);
        });

        group.MapPut("/products/{id:guid}", async (Guid id, Product input, CatalogDbContext db) =>
        {
            var p = await db.Products.FindAsync(id);
            if (p is null) return Results.NotFound();
            p.Name = input.Name;
            p.CategoryId = input.CategoryId;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        group.MapDelete("/products/{id:guid}", async (Guid id, CatalogDbContext db) =>
        {
            var p = await db.Products.FindAsync(id);
            if (p is null) return Results.NotFound();
            db.Products.Remove(p);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        return group;
    }
}
