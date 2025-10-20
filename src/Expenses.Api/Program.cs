using Expenses.Api.Endpoints;
using Expenses.Application.Services;
using Expenses.Domain.Abstractions;
using Expenses.Infrastructure.Configurations;
using Expenses.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Options
builder.Services.Configure<PostgresOptions>(
    builder.Configuration.GetSection(PostgresOptions.SectionName));

// DbContext
var pg = new PostgresOptions();
builder.Configuration.GetSection(PostgresOptions.SectionName).Bind(pg);
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(pg.ConnectionString));

// Auth (Keycloak via JWT Bearer)
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    // Expect Keycloak config via environment variables
    options.Authority = builder.Configuration["Auth:Authority"]; // e.g., https://keycloak/auth/realms/yourrealm
    options.Audience = builder.Configuration["Auth:Audience"];   // e.g., client-id
    options.TokenValidationParameters.ValidateAudience = true;
});
builder.Services.AddAuthorization();
// DI registrations
builder.Services.AddScoped<ICategoryService, Expenses.Infrastructure.Services.CategoryService>();
builder.Services.AddScoped<IStoreService, Expenses.Infrastructure.Services.StoreService>();
builder.Services.AddScoped<IProductService, Expenses.Infrastructure.Services.ProductService>();
builder.Services.AddScoped<IReceiptQueryService, Expenses.Infrastructure.Services.ReceiptQueryService>();
builder.Services.AddScoped<IStatsService, Expenses.Infrastructure.Services.StatsService>();
builder.Services.AddScoped<IReceiptImporter, Expenses.Infrastructure.Services.FfdReceiptImporter>();
var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Map endpoints
app.MapCategoryEndpoints();
app.MapStoreEndpoints();
app.MapProductEndpoints();
app.MapReceiptEndpoints();
app.MapImportEndpoints();
app.MapStatsEndpoints();

app.Run();
