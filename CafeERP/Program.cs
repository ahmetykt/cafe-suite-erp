using CafeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeERP
{
    // Application Bootstrapper (Uygulama Baþlatýcý):
    // Kestrel sunucusunun, Dependency Injection (DI) konteynerinin ve HTTP Middleware (Ara Katman) hattýnýn yapýlandýrýldýðý merkez sýnýf.
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // --- 1. DEPENDENCY INJECTION (Baðýmlýlýk Enjeksiyonu) SERVÝS KAYITLARI ---

            // MVC / Razor Pages Mimarisinin sisteme entegrasyonu.
            builder.Services.AddRazorPages();

            // State Management (Durum Yönetimi) ve Güvenlik Konfigürasyonlarý:
            builder.Services.AddSession(options =>
            {
                // Oturum Zaman Aþýmý (Session Timeout) stratejisi. Aktif olmayan oturumlar sunucu belleðinden temizlenir.
                options.IdleTimeout = TimeSpan.FromMinutes(30);

                // XSS (Cross-Site Scripting) saldýrýlarýna karþý Session Hijacking (Oturum Çalma) korumasý. Çerezlere istemci taraflý (JS) eriþimi engeller.
                options.Cookie.HttpOnly = true;

                // KVKK/GDPR Yasal Uyumluluðu: Çerezin sistemin çekirdek çalýþmasý için zorunlu (Essential) olarak iþaretlenmesi.
                options.Cookie.IsEssential = true;
            });

            // Context Eriþim Servisi: View (Arayüz) katmanýndan Session ve Identity bilgilerine güvenli eriþim (IHttpContextAccessor) saðlar.
            builder.Services.AddHttpContextAccessor();

            // ORM (Object-Relational Mapping) Entegrasyonu: 
            // Entity Framework Core kullanýlarak SQL Server veritabaný baðlamýnýn (DbContext) DI konteynerine eklenmesi.
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
            });

            var app = builder.Build();

            // --- 2. HTTP REQUEST PIPELINE (Ýstek Ýþleme Hattý / Middleware Yapýlandýrmasý) ---

            // Çevre (Environment) Yönetimi: Geliþtirme (Development) ve Canlý (Production) ortamlar için farklý hata yönetimi stratejileri uygulanýr.
            if (!app.Environment.IsDevelopment())
            {
                // Global Exception Handling (Global Hata Yakalama) mekanizmasýnýn devreye alýnmasý.
                app.UseExceptionHandler("/Error");

                // HSTS (HTTP Strict Transport Security): 
                // Ýstemcileri, sunucuyla yalnýzca güvenli (HTTPS) baðlantýlar kurmaya zorlayan güvenlik baþlýðý (Security Header).
                app.UseHsts();
            }

            // Güvenlik Katmaný: HTTP üzerinden gelen tüm istekleri otomatik olarak HTTPS (SSL/TLS) protokolüne yönlendirir.
            app.UseHttpsRedirection();

            // Endpoint Routing: Gelen HTTP isteklerinin hangi Controller/Page'e gideceðini çözümleyen eþleþtirme motoru.
            app.UseRouting();

            // Session Middleware: Kimlik doðrulama (Authentication) ve sepet gibi geçici veri taþýma iþlemleri için oturum mekanizmasýný hattýn içine dahil eder.
            app.UseSession();

            // Authorization Middleware: RBAC (Role-Based Access Control) tabanlý yetki ve eriþim denetimlerini uygular.
            app.UseAuthorization();

            // Statik Dosya (CSS, JS, Resim) sunumu ve Razor Pages endpoint'lerinin rotaya eklenmesi.
            app.MapStaticAssets();
            app.MapRazorPages().WithStaticAssets();

            // Uygulamanýn ayaða kaldýrýlmasý ve sunucunun dinlemeye (Listen) baþlamasý.
            app.Run();
        }
    }
}