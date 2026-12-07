using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Veritabanı (SQLite + EF Core Code First)
var baglantiCumlesi = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=veteriner_klinigi.db";

builder.Services.AddDbContext<UygulamaDbContext>(options =>
    options.UseSqlite(baglantiCumlesi));

// 2. ASP.NET Core Identity ve Rol Yapılandırması
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<UygulamaDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// 3. Ortak Servis Katmanı (MVC, REST API ve MCP araçları aynı servisleri kullanır)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<KlinikServisi>();
builder.Services.AddScoped<VeterinerServisi>();
builder.Services.AddScoped<EvcilHayvanServisi>();
builder.Services.AddScoped<RandevuServisi>();

// 4. MVC + REST API
builder.Services.AddControllersWithViews();

// 5. MCP Sunucusu (ModelContextProtocol.AspNetCore)
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .AddAuthorizationFilters()
    .WithToolsFromAssembly();

var app = builder.Build();

// Başlangıç verilerini yükle (EF Core design-time araçları çalışırken atlanır)
if (!EF.IsDesignTime)
{
    await VeriBaslatici.BaslatAsync(app.Services);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Middleware sırası: UseRouting -> UseAuthentication -> UseAuthorization -> MapControllerRoute
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapMcp("/mcp").RequireAuthorization();

app.Run();
