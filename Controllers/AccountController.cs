using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RestoranProje1.Models;
using RestoranProje1.Services;
using System.Security.Claims;

namespace RestoranProje1.Controllers
{
    // [İster 9]  : Proje MVC tasarım kalıbına uygun geliştirilmiş mi? EVET.
    public class AccountController : Controller
    {
        private readonly RestoranContext _context;

        // [İster 17] : Dependency Injection (DI) kullanılmış mı?
        //              EVET -> Veritabanı bağlamı (Context) Constructor üzerinden enjekte edilmiştir.
        public AccountController(RestoranContext context)
        {
            _context = context;
        }

        // 1. GİRİŞ SAYFASI (GET)
        [HttpGet]
        public IActionResult Login()
        {
            // Eğer kullanıcı zaten giriş yapmışsa direkt panele gönder
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }
            return View();
        }

        // 2. GİRİŞ İŞLEMİ (POST)
        // [İster 24] : Yönetici girişi yapılıyor mu? EVET.
        // [İster 25] : Güvenlik önlemleri (Cookie Auth) alındı mı? EVET.
        [HttpPost]
        [ValidateAntiForgeryToken] // CSRF saldırılarına karşı güvenlik önlemi
        [EnableRateLimiting("deneme")]
        public async Task<IActionResult> Login(string kadi, string sifre)
        {
            // Veritabanından yöneticiyi bul
            var yonetici = _context.Yoneticiler.FirstOrDefault(x => x.YoneticiKullaniciAdi == kadi);

            if (yonetici != null && SifreHelper.Dogrula(sifre, yonetici.YoneticiSifre))
            {
                // Eski düz metin şifre ilk başarılı girişte özete çevrilir
                if (!SifreHelper.OzetMi(yonetici.YoneticiSifre))
                {
                    yonetici.YoneticiSifre = SifreHelper.Hashle(sifre);
                    _context.SaveChanges();
                }

                // [İster 25] : Kullanıcı kimlik bilgilerinin (Claims) oluşturulması
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, yonetici.YoneticiKullaniciAdi),
                    new Claim("FullName", yonetici.YoneticiAdi + " " + yonetici.YoneticiSoyadi),
                    new Claim(ClaimTypes.Role, "Admin")
                };

                bool zayifSifre = sifre.Length < 8;
                if (zayifSifre) claims.Add(new Claim("SifreDegismeli", "1"));

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true, // Beni hatırla özelliği gibi davranır
                    ExpiresUtc = DateTime.UtcNow.AddMinutes(60) // Oturum süresi
                };

                // [İster 25] : Sisteme güvenli giriş yapılması (Cookie oluşturma)
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);

                if (zayifSifre)
                {
                    TempData["Hata"] = "Şifreniz çok zayıf. Devam etmek için en az 8 karakterlik yeni bir şifre belirleyin.";
                    return RedirectToAction("SifreYenile");
                }

                // Admin paneline yönlendirme
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }

            ViewBag.Hata = "Kullanıcı adı veya şifre hatalı!";
            return View();
        }

        // 3. ŞİFRE DEĞİŞTİRME (yalnızca giriş yapmış yönetici, mevcut şifresiyle)
        // Kimlik doğrulamadan şifre sıfırlama güvenlik açığı olduğu için kaldırıldı.
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult SifreYenile()
        {
            ViewBag.Kadi = User.Identity.Name;
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SifreYenile(string mevcutSifre, string yeniSifre, string sifreTekrar)
        {
            var yonetici = _context.Yoneticiler.FirstOrDefault(x => x.YoneticiKullaniciAdi == User.Identity.Name);
            ViewBag.Kadi = User.Identity.Name;

            if (yonetici == null || !SifreHelper.Dogrula(mevcutSifre, yonetici.YoneticiSifre))
                TempData["Hata"] = "Mevcut şifre hatalı.";
            else if (yeniSifre == null || yeniSifre.Length < 8)
                TempData["Hata"] = "Yeni şifre en az 8 karakter olmalıdır.";
            else if (yeniSifre != sifreTekrar)
                TempData["Hata"] = "Girdiğiniz şifreler uyuşmuyor! Lütfen tekrar deneyin.";
            else
            {
                yonetici.YoneticiSifre = SifreHelper.Hashle(yeniSifre);
                _context.SaveChanges();

                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Basarili"] = "Şifreniz güncellendi. Yeni şifrenizle giriş yapın.";
                return RedirectToAction("Login");
            }

            return View();
        }

        // 7. ÇIKIŞ YAP (LOGOUT)
        // [İster 25] : Güvenli çıkış ve oturum sonlandırma.
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home", new { area = "" });
        }
    }
}