using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CafeERP.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace CafeERP.Pages.Admin
{
    // KDS (Kitchen Display System) - Mutfak operasyonlarını ve sipariş hazırlık süreçlerini yöneten Backend sınıfı.
    public class OrdersModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public OrdersModel(ApplicationDbContext context) { _context = context; }

        public List<Order> AktifSiparisler { get; set; } = new List<Order>();

        // RBAC (Role-Based Access Control) Tanımlaması: 
        // Sadece üretim hattında (mutfak/bar) görevli personelin ve üst yönetici rollerinin erişim listesi.
        private readonly string[] mutfakYetkilileri = { "Aşçı", "Baş Aşçı", "Mutfak Şefi", "Mutfak", "Barista", "Müdür", "Yönetici" };

        public async Task<IActionResult> OnGetAsync()
        {
            var role = HttpContext.Session.GetString("UserRole");

            // Authentication (Kimlik Doğrulama) Kontrolü: Oturumu (Session) olmayan anonim istekler reddedilir.
            if (string.IsNullOrEmpty(role))
            {
                return RedirectToPage("/Account/Login");
            }

            // Authorization (Yetkilendirme) ve En Az Ayrıcalık Prensibi Kontrolü:
            // Üretim hattında olmayan (Garson, Kasiyer vb.) personelin KDS ekranına erişimi engellenir.
            if (!mutfakYetkilileri.Contains(role))
            {
                // Oturum İptali (Session Invalidation) ve Yönlendirme Döngüsü (Redirect Loop) Koruması:
                // Yetkisiz bir rol buraya yönlendirildiğinde sistemin git-gel döngüsüne (Infinite Loop) girmemesi için Session temizlenir.
                HttpContext.Session.Remove("UserRole");
                HttpContext.Session.Remove("UserId");

                TempData["ErrorMessage"] = $"Güvenlik İhlali: Sayın personelimiz ({role}), mutfak ekranına erişim yetkiniz bulunmamaktadır!";
                return RedirectToPage("/Account/Login");
            }

            // Eager Loading (Kompleks Nesne Grafı Yükleme): 
            // Siparişler; çalışanları, sipariş detayları ve ürünleriyle birlikte (ThenInclude) 
            // tek bir SQL sorgusunda çekilerek N+1 sorgu performansı problemi önlenmiştir.
            AktifSiparisler = await _context.Orders
                .Include(o => o.Employee)
                .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
                .Where(o => o.Status == "Hazırlanıyor")
                .OrderBy(o => o.OrderDate).ToListAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostTamamlaAsync(int id)
        {
            // İşlem Seviyesinde Güvenlik (Action-Level Security): POST isteği sırasında da rol doğrulaması tekrarlanır.
            var role = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(role) || !mutfakYetkilileri.Contains(role)) return RedirectToPage();

            var siparis = await _context.Orders.FindAsync(id);
            if (siparis != null)
            {
                // State Mutation (Durum Değişimi) ve İş Akışı (Workflow) İlerlemesi:
                // Sipariş durumu "Hazırlanıyor"dan "Teslim Edildi"ye çekilerek Kasa modülünde tahsilat yapılabilir hale getirilir.
                siparis.Status = "Teslim Edildi";

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"#{id} numaralı sipariş başarıyla teslim edildi!";
            }

            // PRG (Post-Redirect-Get) deseni kullanılarak güvenli sayfa yenileme sağlanır.
            return RedirectToPage();
        }
    }
}