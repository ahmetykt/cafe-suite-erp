using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CafeERP.Pages
{
    // Sistemin kök yöneticisi (Root Admin) için tasarlanmýþ baðýmsýz kimlik doðrulama sýnýfý.
    public class LoginModel : PageModel
    {
        public void OnGet() { }

        public IActionResult OnPost(string kullaniciAdý, string sifre)
        {
            // Default Root Credentials (Sistem Baþlatma / Seed Data): 
            // Projenin ilk kurulum (Deployment) aþamasýnda, veritabanýndan baðýmsýz olarak sisteme müdahale edebilmek için Hard-Coded kök yönetici giriþi saðlanmýþtýr.
            if (kullaniciAdý == "admin" && sifre == "1234")
            {
                // Session-Based Authentication (Oturum Tabanlý Kimlik Doðrulama):
                // Kök yönetici yetkisi bellek üzerinde güvenli bir þekilde (Session) mühürlenir.
                HttpContext.Session.SetString("AdminYetki", "Ok");
                return RedirectToPage("/Admin/Index");
            }

            // Validation Feedback (Doðrulama Geri Bildirimi): Hatalý giriþlerde kullanýcýya güvenlik ihlali mesajý döndürülür.
            TempData["Hata"] = "Geçersiz kullanýcý adý veya þifre!";
            return Page();
        }
    }
}