using CafeERP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading.Tasks;

namespace CafeERP.Pages.Products
{
    // Veritabanına yeni ürün ekleme (Create/Insert) işlemlerini yöneten Backend sınıfı.
    public class CreateModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public CreateModel(ApplicationDbContext context)
        {
            _context = context;
        }

        // Two-Way Data Binding (İki Yönlü Veri Bağlama): Formdan gelen HTTP POST verilerini doğrudan Product modeline haritalar.
        [BindProperty]
        public Product Product { get; set; } = new();

        public void OnGet()
        {
            // Foreign Key (Yabancı Anahtar) İlişkileri: 
            // Kullanıcı deneyimini (UX) artırmak ve veri bütünlüğünü sağlamak için Kategori ve Tedarikçi bilgileri SelectList olarak UI katmanına taşınır.
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName");
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName");
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // Server-Side Validation (Sunucu Taraflı Doğrulama): 
            // Model kurallarına (zorunlu alanlar, veri tipleri vb.) uyulup uyulmadığı güvenlik amacıyla kontrol edilir.
            if (!ModelState.IsValid)
            {
                // Hata durumunda formun (State) kaybolmaması için Dropdown verileri (ViewData) yeniden yüklenir.
                ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName");
                ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName");
                return Page();
            }

            // İş Kuralı (Business Rule): Sisteme yeni eklenen bir ürün varsayılan olarak aktif statüde (IsActive = true) başlar.
            Product.IsActive = true;

            // Entity Framework Core - Unit of Work & Asenkron Insert İşlemi
            _context.Products.Add(Product);
            await _context.SaveChangesAsync();

            // PRG (Post-Redirect-Get) Deseni: Başarılı kayıt sonrası formun F5 ile yanlışlıkla tekrar gönderilmesini (Double Submit) engellemek için listeleme ekranına yönlendirilir.
            return RedirectToPage("/Admin/Index");
        }
    }
}