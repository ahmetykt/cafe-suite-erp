using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CafeERP.Pages
{
    // Application Entry Point (Uygulama Giriþ Noktasý):
    // Kök dizine (/) gelen HTTP GET isteklerini ana operasyon modülüne yönlendiren Router sýnýfý.
    public class IndexModel : PageModel
    {
        public IActionResult OnGet()
        {
            // Server-Side Redirect (Sunucu Taraflý Yönlendirme):
            // Kullanýcý ana domaine eriþtiðinde, bekleme yapmaksýzýn 302 Found HTTP kodu ile doðrudan "Müþteri Menüsü" modülüne aktarýlýr.
            return RedirectToPage("/Menu/Index");
        }
    }
}