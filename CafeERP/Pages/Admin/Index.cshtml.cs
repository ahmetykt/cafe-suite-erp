using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CafeERP.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

namespace CafeERP.Pages.Admin
{
    // Ürün kataloğunun yönetimi, sayfalama  ve stok işlemlerini kapsayan Backend Controller sınıfı.
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public IndexModel(ApplicationDbContext context) { _context = context; }

        public List<Product> ProductList { get; set; } = new List<Product>();

        // Pagination (Sayfalama) Yapılandırması
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        private const int PageSize = 6; // Veritabanı yükünü hafifletmek için sayfa başı veri limiti (Server-Side Pagination).

        public async Task<IActionResult> OnGetAsync(int p = 1)
        {
            var role = HttpContext.Session.GetString("UserRole");

            // RBAC (Role-Based Access Control): Ürün kataloğuna (CRUD işlemleri) sadece üst yönetimin erişimi vardır.
            if (string.IsNullOrEmpty(role)) return RedirectToPage("/Account/Login");

            if (role != "Müdür" && role != "Yönetici")
            {
                HttpContext.Session.Remove("UserRole");
                HttpContext.Session.Remove("UserId");
                TempData["ErrorMessage"] = "Yönetim paneline sadece Müdür ve Yöneticiler erişebilir!";
                return RedirectToPage("/Account/Login");
            }

            // Sayfalama Algoritması: Toplam ürün sayısı hesaplanarak dinamik sayfa sayısı (TotalPages) belirlenir.
            CurrentPage = p < 1 ? 1 : p;
            var totalItems = await _context.Products.CountAsync();
            TotalPages = (int)Math.Ceiling(totalItems / (double)PageSize);
            if (CurrentPage > TotalPages && TotalPages > 0) CurrentPage = TotalPages;

            // Optimizasyon (Eager Loading & Pagination): 
            // Tüm veriyi belleğe almak yerine LINQ (Skip/Take) kullanılarak sadece aktif sayfanın verisi SQL'den çekilir.
            ProductList = await _context.Products
                .Include(pr => pr.Category)
                .OrderByDescending(pr => pr.ProductId)
                .Skip((CurrentPage - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Müdür" && role != "Yönetici") return RedirectToPage();

            // Referential Integrity (Referans Bütünlüğü) Kontrolü: 
            // Silinmek istenen ürünün OrderDetails (Sipariş Geçmişi) tablosunda kaydı olup olmadığı kontrol edilir (Include).
            var product = await _context.Products.Include(pr => pr.OrderDetails).FirstOrDefaultAsync(pr => pr.ProductId == id);

            if (product != null)
            {
                // İş Kuralı (Business Rule): Sipariş geçmişi olan (satışı yapılmış) bir ürün veritabanından Hard-Delete yapılamaz.
                if (product.OrderDetails != null && product.OrderDetails.Any())
                {
                    TempData["ErrorMessage"] = "Veri Bütünlüğü Koruması: Sipariş geçmişi olan bir ürün sistemden tamamen silinemez!";
                }
                else
                {
                    _context.Products.Remove(product);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Ürün sistemden başarıyla silindi.";
                }
            }
            return RedirectToPage(new { p = CurrentPage });
        }

        public async Task<IActionResult> OnPostHizliStokEkleAsync(int id)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Müdür" && role != "Yönetici") return RedirectToPage();

            var urun = await _context.Products.FindAsync(id);
            if (urun != null)
            {
                // Acil Durum Stok Operasyonu (Quick Stock Replenishment):
                urun.StockQuantity += 30;
                _context.Entry(urun).State = EntityState.Modified;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"{urun.ProductName} ürününe operasyonel olarak 30 adet stok tanımlandı.";
            }
            return RedirectToPage(new { p = CurrentPage });
        }
    }
}