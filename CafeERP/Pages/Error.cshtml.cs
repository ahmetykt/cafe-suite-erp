using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace CafeERP.Pages
{
    // Global Exception Handling (Global Hata Yönetimi): 
    // Uygulama genelinde yakalanamayan (Unhandled) hatalarýn son kullanýcýya güvenli bir þekilde sunulmasýndan sorumlu Controller.

    // Security & Caching (Güvenlik ve Önbellek): Hata sayfalarýnýn tarayýcý veya proxy sunucular tarafýndan belleðe (Cache) alýnmasýný engeller.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]

    // CSRF Protection (Siteler Arasý Ýstek Sahtekarlýðý): POST iþlemlerinde hata alýnýrsa doðrulama token'ýný göz ardý eder.
    [IgnoreAntiforgeryToken]
    public class ErrorModel : PageModel
    {
        // Correlation ID (Korelasyon Kimliði): Hatanýn log (kayýt) sistemindeki izini sürmek için benzersiz bir bilet numarasý oluþturur.
        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        private readonly ILogger<ErrorModel> _logger;

        public ErrorModel(ILogger<ErrorModel> logger)
        {
            _logger = logger;
        }

        public void OnGet()
        {
            // Trace Identifier (Ýz Sürücü): Sunucudaki aktif aktivite numarasýný veya HTTP baðlamýndaki iz numarasýný yakalar.
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

            // Opsiyonel: Hata sayfasýna düþüldüðünde arka planda loglama yapýlabilir.
            _logger.LogError($"Sistemde beklenmeyen bir hata oluþtu. Request ID: {RequestId}");
        }
    }
}