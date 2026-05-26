using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CafeERP.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;

namespace CafeERP.Pages.Account
{
    // Personel kimlik doğrulama (Authentication) ve rol tabanlı yönlendirme (Authorization) süreçlerini yöneten sınıf.
    public class LoginModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        // Veritabanı bağlamı, Bağımlılık Enjeksiyonu (Dependency Injection) prensibiyle içeri alınmıştır.
        public LoginModel(ApplicationDbContext context) { _context = context; }

        [BindProperty]
        public string Username { get; set; }

        [BindProperty]
        public string Password { get; set; }

        public async Task<IActionResult> OnPostAsync()
        {
            // Güvenlik: Form verilerinin eksiksiz geldiği doğrulanır.
            if (!ModelState.IsValid) return Page();

            // Veritabanı Sorgusu: Trim() metodu ile kullanıcı girişlerindeki olası boşluk (whitespace) hataları tolere edilmiştir.
            var user = await _context.Employees
                .FirstOrDefaultAsync(u => u.FirstName.Trim() == Username.Trim() && u.Password == Password);

            if (user != null)
            {
                var rol = user.Role;

                // RBAC Kalkanı (En Az Ayrıcalık Prensibi - Principle of Least Privilege): 
                // Sisteme giriş yapması gerekmeyen fiziksel personelin dijital erişimi engellenmiştir.
                string[] yetkisizEkip = { "Güvenlik", "Temizlikçi", "Vale", "Halkla İlişkiler", "Bulaşıkçı" };
                if (yetkisizEkip.Contains(rol))
                {
                    ModelState.AddModelError(string.Empty, $"Güvenlik İhlali: Sayın {user.FirstName}, işletmedeki rolünüz ({rol}) dijital sisteme erişim gerektirmediğinden girişiniz reddedilmiştir!");
                    return Page();
                }

                // Oturum Yönetimi (Session): Yetkili personelin kimlik ve yetki bilgileri sunucu belleğinde (Session) şifrelenerek tutulur.
                HttpContext.Session.SetString("UserRole", rol);
                HttpContext.Session.SetString("UserName", user.FirstName);
                HttpContext.Session.SetInt32("UserId", user.EmployeeId);

                // Dinamik Yönlendirme (Dynamic Routing): Personel, sahip olduğu role uygun modüle yönlendirilir.

                // 1. Üst Yönetim -> Finans ve Performans Dashboard'una
                if (rol == "Müdür" || rol == "Yönetici") return RedirectToPage("/Admin/Index");

                // 2. Kasa Departmanı -> Sipariş Ödeme ve Kapanış Paneline
                if (rol == "Kasiyer") return RedirectToPage("/Admin/Cashier");

                // 3. Saha Ekibi -> Dijital Adisyon ve Menü Ekranına
                string[] sahaEkibi = { "Garson", "Barista", "Komi" };
                if (sahaEkibi.Contains(rol)) return RedirectToPage("/Menu/Index");

                // 4. Mutfak Ekibi -> KDS (Kitchen Display System - Mutfak Sipariş Ekranı) Paneline 
                string[] mutfakEkibi = { "Aşçı", "Baş Aşçı", "Mutfak Şefi", "Mutfak" };
                if (mutfakEkibi.Contains(rol)) return RedirectToPage("/Admin/Orders");
            }

            // Hata Yönetimi: Hatalı giriş loglanmaz, sadece kullanıcıya standart hata mesajı dönülür.
            ModelState.AddModelError(string.Empty, "Kullanıcı adı veya şifre hatalı!");
            return Page();
        }

        // Güvenli Çıkış (Logout): Mevcut oturumu (Session) sonlandırır ve verileri temizler.
        public IActionResult OnGetLogout()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Menu/Index");
        }
    }
}