using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using CafeERP.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;

namespace CafeERP.Pages.Menu
{
    // Oturum Yönetimi (Session Management) tabanlı Dijital Menü ve Sipariş Entegrasyon Sınıfı
    public class MenuModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public MenuModel(ApplicationDbContext context) { _context = context; }

        public IList<Product> Products { get; set; } = default!;
        public IList<Category> Categories { get; set; } = default!;
        public IList<CafeERP.Models.Table> Masalar { get; set; } = default!;

        // Geçici Bellek (In-Memory) Veri Yapısı: Sipariş onaylanana kadar ürünler Session'da tutulur.
        public List<int> Sepetim { get; set; } = new List<int>();
        public string AktifMasa { get; set; }

        // Erişim Kontrol Listesi (ACL - Access Control List): Sipariş operasyonuna yetkili roller.
        private readonly string[] siparisAlabilenler = { "Garson", "Barista", "Komi", "Müdür", "Yönetici" };

        public async Task<IActionResult> OnGetAsync()
        {
            var role = HttpContext.Session.GetString("UserRole");

            // Authorization (Yetkilendirme): Personel girişi yapılmış ancak rolü sipariş almaya uygun değilse erişim reddedilir.
            if (!string.IsNullOrEmpty(role) && !siparisAlabilenler.Contains(role))
            {
                TempData["ErrorMessage"] = $"ERP Güvenlik İhlali: Sayın personelimiz ({role}), sipariş paneline erişim yetkiniz bulunmamaktadır.";
                HttpContext.Session.Remove("UserRole");
                HttpContext.Session.Remove("UserId");
                return RedirectToPage("/Account/Login");
            }

            // State (Durum) Okuma: Aktif çalışılan masa bilgisi Session'dan çekilir.
            AktifMasa = HttpContext.Session.GetString("AktifMasa");
            Categories = await _context.Categories.ToListAsync();
            Products = await _context.Products.Include(p => p.Category).Where(p => p.IsActive == true).ToListAsync();
            Masalar = await _context.Tables.OrderBy(t => t.TableId).ToListAsync();

            // JSON Deserialization: Sepet verisi sunucu belleğinden liste formatına dönüştürülür.
            var sepetJson = HttpContext.Session.GetString("Sepet");
            if (!string.IsNullOrEmpty(sepetJson))
                Sepetim = JsonSerializer.Deserialize<List<int>>(sepetJson);

            return Page();
        }

        public async Task<IActionResult> OnPostSetMasaAsync(int tableId)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(role) || !siparisAlabilenler.Contains(role)) return RedirectToPage();

            var secilenMasa = await _context.Tables.FindAsync(tableId);
            if (secilenMasa != null)
            {
                // Masa Durumu (Table State) Yönetimi: Rezerve masalar üzerinden de sipariş başlatılabilir.
                // Gerçek durum değişikliği sipariş mutfağa iletildiğinde yapılacaktır.
                HttpContext.Session.SetString("AktifMasa", secilenMasa.TableNumber);
                HttpContext.Session.SetInt32("AktifMasaId", secilenMasa.TableId);
            }
            return RedirectToPage();
        }

        // Stok Tutarlılığı (Stock Consistency) ve Envanter Doğrulaması
        public async Task<IActionResult> OnPostSepeteEkleAsync(int id)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(role) || !siparisAlabilenler.Contains(role))
                return new JsonResult(new { success = false, message = "Yetki Hatası!" });

            // İş Kuralı Validasyonu: Masa seçilmeden sepete ürün eklenemez.
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("AktifMasa")))
                return new JsonResult(new { success = false, message = "DİKKAT: İşleme başlamadan önce bir masa seçmelisiniz!" });

            var urun = await _context.Products.FindAsync(id);
            if (urun == null) return new JsonResult(new { success = false, message = "Ürün bulunamadı!" });

            var sepetJson = HttpContext.Session.GetString("Sepet");
            List<int> sepetIds = string.IsNullOrEmpty(sepetJson) ? new List<int>() : JsonSerializer.Deserialize<List<int>>(sepetJson);

            int sepettekiMiktar = sepetIds.Count(x => x == id);

            // Gerçek Zamanlı Stok Kontrolü (Real-Time Inventory Check)
            if (sepettekiMiktar >= urun.StockQuantity)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = $"STOK YETERSİZ! Bu üründen envanterde sadece {urun.StockQuantity} adet kalmıştır."
                });
            }

            sepetIds.Add(id);
            HttpContext.Session.SetString("Sepet", JsonSerializer.Serialize(sepetIds));
            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostSepetEksiltAsync(int id)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(role) || !siparisAlabilenler.Contains(role)) return new JsonResult(new { success = false });

            var sepetJson = HttpContext.Session.GetString("Sepet");
            if (string.IsNullOrEmpty(sepetJson)) return new JsonResult(new { success = false });

            List<int> sepetIds = JsonSerializer.Deserialize<List<int>>(sepetJson);
            if (sepetIds.Contains(id)) { sepetIds.Remove(id); }

            HttpContext.Session.SetString("Sepet", JsonSerializer.Serialize(sepetIds));
            return new JsonResult(new { success = true });
        }

        public IActionResult OnPostSepetiTemizle()
        {
            HttpContext.Session.Remove("Sepet");
            return RedirectToPage();
        }

        // Sipariş Kümeleme (Order Aggregation) ve Veritabanı İşlemleri (Transaction Management)
        public async Task<IActionResult> OnPostSiparişiOnaylaAsync()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(role) || !siparisAlabilenler.Contains(role)) return RedirectToPage();

            var userId = HttpContext.Session.GetInt32("UserId");
            var masaId = HttpContext.Session.GetInt32("AktifMasaId");
            var sepetJson = HttpContext.Session.GetString("Sepet");

            if (string.IsNullOrEmpty(sepetJson) || !masaId.HasValue) return RedirectToPage();

            var sepetIds = JsonSerializer.Deserialize<List<int>>(sepetJson);

            // 1. Durum Kontrolü (State Check): İlgili masanın hazırlık aşamasında aktif bir adisyonu var mı?
            var aktifSiparis = await _context.Orders
                .FirstOrDefaultAsync(o => o.TableId == masaId.Value && o.Status == "Hazırlanıyor");

            // 2. Yeni Kayıt (Instantiation): Aktif adisyon yoksa sıfırdan oluştur.
            if (aktifSiparis == null)
            {
                aktifSiparis = new Order
                {
                    TableId = masaId.Value,
                    EmployeeId = userId,
                    OrderDate = DateTime.Now,
                    Status = "Hazırlanıyor",
                    TotalAmount = 0
                };
                _context.Orders.Add(aktifSiparis);
                await _context.SaveChangesAsync();
            }

            // 3. Masa Durum Güncellemesi (Table State Mutation)
            var masa = await _context.Tables.FindAsync(masaId.Value);
            if (masa != null) masa.Status = "Dolu";

            // 4. İlişkisel Veri Ekleme ve Stok Senkronizasyonu (Stock Synchronization)
            decimal eklenecekTutar = 0;
            foreach (var grup in sepetIds.GroupBy(id => id))
            {
                var urun = await _context.Products.FindAsync(grup.Key);
                if (urun != null)
                {
                    // Envanterden stok düşümü
                    urun.StockQuantity -= grup.Count();
                    if (urun.StockQuantity < 0) urun.StockQuantity = 0;
                    _context.Entry(urun).State = EntityState.Modified;

                    // Adisyon detaylarının (OrderLines) mevcut veya yeni siparişe bağlanması
                    _context.OrderDetails.Add(new OrderDetail
                    {
                        OrderId = aktifSiparis.OrderId,
                        ProductId = grup.Key,
                        Quantity = grup.Count(),
                        UnitPrice = urun.Price
                    });

                    eklenecekTutar += (urun.Price * grup.Count());
                }
            }

            // 5. Konsolide Hesaplama ve Veritabanına Yansıtma (Unit of Work Commit)
            aktifSiparis.TotalAmount += eklenecekTutar;
            await _context.SaveChangesAsync();

            // Bellek Temizliği (Garbage Collection / Session Clear)
            HttpContext.Session.Remove("Sepet");
            TempData["SuccessMessage"] = "Sipariş mutfağa iletildi ve adisyona başarılı bir şekilde yansıtıldı.";
            return RedirectToPage();
        }
    }
}