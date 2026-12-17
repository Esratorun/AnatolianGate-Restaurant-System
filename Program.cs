using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using RestoranProje1.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. Veritabaný Baðlantýsý (Zaten Vardý - Scoped)
builder.Services.AddDbContext<RestoranContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- EKLENEN KISIM BAÞLANGIÇ (Dependency Injection Tanýmlarý) ---

// [Ýster 15]: Dependency Injection
// Singleton: Uygulama kapanana kadar yaþayan servis (Ýstatistik Sayacý için)
builder.Services.AddSingleton<RestoranProje1.Services.IIstatistikService, RestoranProje1.Services.IstatistikService>();

// Transient: Her istekte yeniden oluþturulan servis (Resim Yükleme için hafif servis)
builder.Services.AddTransient<RestoranProje1.Services.IResimService, RestoranProje1.Services.ResimService>();

// --- EKLENEN KISIM BÝTÝÞ ---

// 2. Authentication (Giriþ Sistemi)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        // Baska siteden gelen isteklerde oturum cerezi gonderilmez (CSRF)
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.HttpOnly = true;
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

// Tum POST istekleri sahtecilik (CSRF) anahtari ister
builder.Services.AddControllersWithViews(o => o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));

// Giris ve rezervasyon sorgulamada deneme siniri: IP basina 5 dakikada 10
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("deneme", ctx => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "-",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
});

var app = builder.Build();

// Eski duz metin sifreleri acilista bir kez ozete cevir
using (var kapsam = app.Services.CreateScope())
{
    try
    {
        var db = kapsam.ServiceProvider.GetRequiredService<RestoranContext>();
        foreach (var m in db.Musteriler.ToList())
            if (!string.IsNullOrEmpty(m.MusteriSifre) && !RestoranProje1.Services.SifreHelper.OzetMi(m.MusteriSifre))
                m.MusteriSifre = RestoranProje1.Services.SifreHelper.Hashle(m.MusteriSifre);
        foreach (var y in db.Yoneticiler.ToList())
            if (!string.IsNullOrEmpty(y.YoneticiSifre) && !RestoranProje1.Services.SifreHelper.OzetMi(y.YoneticiSifre))
                y.YoneticiSifre = RestoranProje1.Services.SifreHelper.Hashle(y.YoneticiSifre);
        db.SaveChanges();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Sifre donusumu yapilamadi");
    }
}

// Pipeline Ayarlarý...
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// Zayif sifreyle giren yonetici sifresini degistirmeden panele giremez
app.Use(async (context, next) =>
{
    if (context.User.HasClaim("SifreDegismeli", "1") && context.Request.Path.StartsWithSegments("/Admin"))
    {
        context.Response.Redirect("/Account/SifreYenile");
        return;
    }
    await next();
});

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();