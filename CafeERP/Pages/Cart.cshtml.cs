using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using CafeERP.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

namespace CafeERP.Pages
{
    // Sepet öğelerinin geçici olarak bellekte (In-Memory) tutulmasını sağlayan DTO (Data Transfer Object) sınıfı.
    public class SepetElemani
    {
        public Product Urun { get; set; }
        public int Adet { get; set; }
    }

    // Sepet yönetimi (Cart Management) ve sipariş onaylama (Checkout Process) süreçlerini yürüten Controller sınıfı.
    public class CartModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public CartModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<SepetElemani> SepettekiUrunler { get; set; } = new List<SepetElemani>();
        public decimal ToplamTutar { get; set; } = 0;

        public async Task OnGetAsync()
        {
            // State Retrieval (Durum Okuma): Kullanıcının Session'da JSON formatında tutulan sepet verisi alınır.
            var sepetJson = HttpContext.Session.GetString("Sepet");

            if (!string.IsNullOrEmpty(sepetJson))
            {
                // JSON Deserialization: ID listesi elde edilir.
                var sepetIds = JsonSerializer.Deserialize<List<int>>(sepetJson);

                // Veritabanı Optimizasyonu: Sepetteki tüm ürünler "IN (...)" sorgusu ile tek seferde (Single Query) çekilir.
                var urunler = await _context.Products
                    .Where(p => sepetIds.Contains(p.ProductId))
                    .ToListAsync();

                // Veri Kümeleme (Data Aggregation): Sepette birden fazla eklenen aynı ürünler LINQ GroupBy ile gruplanır.
                var gruplanmisIdler = sepetIds.GroupBy(id => id);

                foreach (var grup in gruplanmisIdler)
                {
                    var urun = urunler.FirstOrDefault(p => p.ProductId == grup.Key);
                    if (urun != null)
                    {
                        int miktar = grup.Count();
                        SepettekiUrunler.Add(new SepetElemani
                        {
                            Urun = urun,
                            Adet = miktar
                        });

                        // Dinamik Fiyat Hesaplaması
                        ToplamTutar += urun.Price * miktar;
                    }
                }
            }
        }

        // Sepet Temizleme: Geçici belleği (Session) boşaltır.
        public IActionResult OnPostBosalt()
        {
            HttpContext.Session.Remove("Sepet");
            return RedirectToPage();
        }

        // Kritik İşlem (Critical Transaction): Siparişi veritabanına kaydetme ve stokları eşzamanlı olarak düşme.
        public async Task<IActionResult> OnPostOnaylaAsync()
        {
            var sepetJson = HttpContext.Session.GetString("Sepet");
            if (string.IsNullOrEmpty(sepetJson)) return RedirectToPage();

            var sepetIds = JsonSerializer.Deserialize<List<int>>(sepetJson);
            if (sepetIds == null || !sepetIds.Any()) return RedirectToPage();

            // Veri Bütünlüğü (Data Integrity) Kontrolü: Siparişin bağlanacağı masanın Primary Key (ID) değeri Session'dan alınır.
            int? secilenMasaId = HttpContext.Session.GetInt32("AktifMasaId");

            if (!secilenMasaId.HasValue)
            {
                TempData["ErrorMessage"] = "Sistem Hatası: Siparişin yönlendirileceği masa seçilmemiş!";
                return RedirectToPage("/Menu/Index");
            }

            // Yeni Adisyon Oluşturma (Order Instantiation)
            var yeniSiparis = new Order
            {
                OrderDate = DateTime.Now,
                TableId = secilenMasaId.Value,
                Status = "Yeni Sipariş",
                TotalAmount = 0m
            };

            // OrderId'nin oluşması (Identity Seed) için ana sipariş tablosu DB'ye kaydedilir.
            _context.Orders.Add(yeniSiparis);
            await _context.SaveChangesAsync();

            var urunler = await _context.Products.Where(p => sepetIds.Contains(p.ProductId)).ToListAsync();

            foreach (var grup in sepetIds.GroupBy(id => id))
            {
                var urun = urunler.FirstOrDefault(p => p.ProductId == grup.Key);
                if (urun != null)
                {
                    int miktar = grup.Count();
                    yeniSiparis.TotalAmount += urun.Price * miktar;

                    // Sipariş Detaylarının (OrderLines) ana siparişe bağlanması (Foreign Key Mapping).
                    yeniSiparis.OrderDetails.Add(new OrderDetail
                    {
                        OrderId = yeniSiparis.OrderId,
                        ProductId = urun.ProductId,
                        Quantity = miktar,
                        UnitPrice = urun.Price
                    });

                    // Performans ve Eşzamanlılık Optimizasyonu (Concurrency & Raw SQL Execution):
                    // Yüksek trafikli anlarda EF Core'un State Tracking mekanizmasını atlayarak, 
                    // stok miktarını veritabanı seviyesinde doğrudan (Raw SQL) güncelleyerek olası Deadlock ve tutarsızlıkları önleriz.
                    await _context.Database.ExecuteSqlRawAsync(
                        "UPDATE Products SET StockQuantity = CASE WHEN StockQuantity - {0} < 0 THEN 0 ELSE StockQuantity - {0} END WHERE ProductId = {1}",
                        miktar, urun.ProductId);
                }
            }

            // Masa Durum Değişimi (State Mutation): İlgili masa arayüzde dolu (Kırmızı) gözükmesi için güncellenir.
            var masa = await _context.Tables.FindAsync(secilenMasaId.Value);
            if (masa != null) masa.Status = "Dolu";

            // Detay tabloları ve masa değişiklikleri Unit of Work prensibiyle tek seferde (Commit) kaydedilir.
            await _context.SaveChangesAsync();

            // Oturum Temizliği (Garbage Collection): Sipariş süreci tamamlandığı için bellekte tutulan masa ve sepet verileri yok edilir.
            HttpContext.Session.Remove("Sepet");
            HttpContext.Session.Remove("AktifMasa");
            HttpContext.Session.Remove("AktifMasaId");

            TempData["SuccessMessage"] = "Sipariş mutfak KDS ekranına iletildi ve stok hareketleri işlendi.";

            return RedirectToPage("/Menu/Index");
        }
    }
}