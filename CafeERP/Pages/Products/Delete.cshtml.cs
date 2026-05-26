using CafeERP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace CafeERP.Pages.Products
{
    // Veritabanýndaki kayýtlarý kalýcý olarak silme (Hard-Delete) ve onay süreçlerini yöneten Backend sýnýfý.
    public class DeleteModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public DeleteModel(ApplicationDbContext context)
        {
            _context = context;
        }

        // State Management: Silinecek ürünün bilgileri HTTP GET ve POST arasýnda bu property üzerinden taþýnýr.
        [BindProperty]
        public Product Product { get; set; } = default!;

        // HTTP GET: Kullanýcý silme butonuna bastýðýnda, kaydýn detaylarýný onay ekranýna (UI) taþýr.
        public async Task<IActionResult> OnGetAsync(int? id)
        {
            // Null Check Guard: ID parametresi olmadan sayfaya doðrudan eriþilmesini engeller.
            if (id == null) return NotFound();

            // Eager Loading (Include): Ürünü gösterirken Kategori adýnýn null gelmemesi için iliþkisel tabloyu da (JOIN) belleðe alýrýz.
            var product = await _context.Products.Include(p => p.Category).FirstOrDefaultAsync(m => m.ProductId == id);

            // Veri Doðrulama (Data Validation): Eðer URL'den girilen ID veritabanýnda yoksa 404 Not Found döner.
            if (product == null) return NotFound();

            Product = product;
            return Page();
        }

        // HTTP POST: Kullanýcý "Kalýcý Olarak Sil" (Destructive Action) butonuna bastýðýnda tetiklenir.
        public async Task<IActionResult> OnPostAsync(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                Product = product;

                // Hard-Delete Operasyonu: Kaydý veritabanýndan fiziksel olarak siler.
                // Not: Referential Integrity (Ýliþkisel Veri Bütünlüðü) korumasý Index sayfasýndaki Delete metodunda saðlanmýþtýr.
                _context.Products.Remove(Product);
                await _context.SaveChangesAsync();
            }

            // Post-Redirect-Get (PRG) Deseni: Ýþlem bittikten sonra güvenli bir þekilde Yönetim Paneline yönlendirilir.
            return RedirectToPage("/Admin/Index");
        }
    }
}