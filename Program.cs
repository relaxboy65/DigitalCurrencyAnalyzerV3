using DigitalCurrencyAnalyzerV3.Data;
using DigitalCurrencyAnalyzerV3.Endpoints;
using DigitalCurrencyAnalyzerV3.Extensions;
using DigitalCurrencyAnalyzerV3.Models;
using DigitalCurrencyAnalyzerV3.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// =============================
// Database (SQLite)
// =============================
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// =============================
// Settings binding
// =============================
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<ApiSettings>(builder.Configuration.GetSection("Apis"));

// =============================
// JWT Authentication
// =============================
builder.Services.AddJwtAuthentication(builder.Configuration);

// =============================
// Swagger
// =============================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// =============================
// HttpClient + Services
// =============================
builder.Services.AddHttpClient();                   // IHttpClientFactory عمومی
builder.Services.AddHttpClient<TwelveDataClient>(); // Typed client برای TwelveData
builder.Services.AddScoped<AnalyzerService>();      // سرویس تحلیل

// =============================
// Caching (برای ثبت‌نام دو مرحله‌ای)
// =============================
builder.Services.AddMemoryCache();

// =============================
// Port binding (Railway)
// =============================
var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://*:{port}");

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });


// =============================
// Build app
// =============================
var app = builder.Build();

// =============================
// Middleware
// =============================
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// =============================
// Ensure DB
// =============================
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// =============================
// Redirect root
// =============================
app.MapGet("/", () => Results.Redirect("/login.html"));

// =============================
// Endpoints
// =============================
app.MapAdminEndpoints();
app.MapAnalyzerEndpoints();
app.MapUserAuthEndpoints();
app.MapUserSubscriptionEndpoints();
app.MapAdminSubscriptionEndpoints();
app.MapCurrencyEndpoints();


// =============================
// Run
// =============================
app.Run();
