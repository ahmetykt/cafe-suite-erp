using CafeERP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace CafeERP.Pages.Products
{
    // Veritabanındaki mevcut kayıtların güncellenmesi (Update) ve iş kurallarının işletilmesinden sorumlu Backend sınıfı.
    public class EditModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public EditModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Product Product { get; set; } = default!;

        // HTTP GET: Düzenlenecek kaydın veritabanından çekilip forma (UI) basılmasını sağlar.
        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products.FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null) return NotFound();

            Product = product;

            // Veri Bağlama (Data Binding): Kategori ve Tedarikçi listeleri, mevcut ürünün seçili (Selected) değeriyle birlikte UI'a gönderilir.
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", Product.CategoryId);
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName", Product.SupplierId);

            return Page();
        }

        // HTTP POST: Formdan gelen güncel verilerin validasyonunu ve veritabanı işlemelerini (Transaction) yapar.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                // Sunucu Taraflı Doğrulama (Server-Side Validation) başarısız olursa state korunarak sayfa yeniden yüklenir.
                ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", Product.CategoryId);
                ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName", Product.SupplierId);
                return Page();
            }

            // Dinamik Durum Yönetimi (Dynamic State Mutation): 
            // İş kuralı gereği, stok miktarı 0'ın üzerindeyse ürün otomatik olarak aktif (IsActive = true), aksi halde pasif (IsActive = false) statüye çekilir.
            if (Product.StockQuantity > 0)
            {
                Product.IsActive = true;
            }
            else
            {
                Product.IsActive = false;
            }

            // Entity State Tracking (Varlık Durum Takibi):
            // Bütün nesneyi baştan yaratmak yerine, EF Core'a nesnenin sadece değişen (Modified) alanlarını güncellemesi talimatı verilir.
            _context.Attach(Product).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            // PRG (Post-Redirect-Get) Deseni: Başarılı güncelleme sonrası yönetim paneline güvenli yönlendirme.
            return RedirectToPage("/Admin/Index");
        }
    }
}