using CafeERP.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CafeERP.Pages.Admin
{
    // Kasa işlemleri, tahsilat ve adisyon kapatma süreçlerini yöneten PageModel sınıfı.
    public class CashierModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        // Veritabanı bağlamı, Dependency Injection (Bağımlılık Enjeksiyonu) ile sınıfa dahil edilmiştir.
        public CashierModel(ApplicationDbContext context) { _context = context; }

        public List<Order> ActiveOrders { get; set; } = new List<Order>();

        public async Task<IActionResult> OnGetAsync()
        {
            var role = HttpContext.Session.GetString("UserRole");

            // RBAC (Role-Based Access Control) Güvenlik Kalkanı:
            // Sadece finansal yetkisi olan rollerin (Kasiyer ve Üst Yönetim) bu sayfaya erişimine izin verilir.
            if (string.IsNullOrEmpty(role)) return RedirectToPage("/Account/Login");

            if (role != "Müdür" && role != "Yönetici" && role != "Kasiyer")
            {
                // Yetkisiz erişim (Unauthorized Access) denemesi durumunda oturum temizlenir ve logine atılır.
                HttpContext.Session.Remove("UserRole");
                HttpContext.Session.Remove("UserId");
                TempData["ErrorMessage"] = "Kasa paneline erişim yetkiniz bulunmamaktadır!";
                return RedirectToPage("/Account/Login");
            }

            // Veri Çekme Optimizasyonu (Eager Loading): 
            // Include metotları ile "Masa" ve "Personel" tabloları JOIN edilerek N+1 sorgu problemi önlenmiştir.
            ActiveOrders = await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.Employee)
                .Where(o => o.Status != "Tamamlandı" && o.Status != "İptal")
                .OrderBy(o => o.OrderDate)
                .ToListAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostHesapKapatAsync(int orderId, int tableId)
        {
            // İşlem Güvenliği (Action-Level Security): Kötü niyetli POST isteklerine karşı rol kontrolü tekrarlanır.
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Müdür" && role != "Yönetici" && role != "Kasiyer") return RedirectToPage();

            var siparis = await _context.Orders.FindAsync(orderId);
            var masa = await _context.Tables.FindAsync(tableId);

            if (siparis != null && masa != null)
            {
                // Kritik İş Kuralı (Core Business Logic) Doğrulaması: 
                // Mutfak operasyonu bitmeden (ürünler teslim edilmeden) tahsilat yapılması sistem tarafından engellenir.
                if (siparis.Status == "Hazırlanıyor")
                {
                    TempData["ErrorMessage"] = $"HATA: {masa.TableNumber} masasının ürünleri henüz mutfaktan teslim edilmedi! Önce mutfağın siparişi tamamlaması gerekiyor.";
                    return RedirectToPage();
                }

                // Durum (State) Yönetimi: Sipariş kapatılır ve bağlı olduğu masa eşzamanlı olarak boşa çıkartılır.
                siparis.Status = "Tamamlandı";
                masa.Status = "Boş";

                // Unit of Work prensibiyle tüm değişiklikler tek bir transaction (işlem) olarak veritabanına yansıtılır.
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{masa.TableNumber} numaralı masanın ödemesi alındı. Masa artık boş!";
            }

            // Post-Redirect-Get (PRG) deseni kullanılarak formun yanlışlıkla tekrar gönderilmesi (Double Post) engellenir.
            return RedirectToPage();
        }
    }
}