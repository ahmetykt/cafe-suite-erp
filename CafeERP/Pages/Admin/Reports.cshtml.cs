using CafeERP.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CafeERP.Pages.Admin
{
    // İşletmenin finansal durumunu (Ciro, Kâr, Kasa) analiz eden ve raporlayan Backend Dashboard sınıfı.
    public class ReportsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        public ReportsModel(ApplicationDbContext context) { _context = context; }

        public decimal DailyRevenue { get; set; }
        public decimal DailyProfit { get; set; }
        public decimal TotalCashInHand { get; set; }
        public decimal YesterdayClosing { get; set; }
        public int TotalOrdersCount { get; set; }
        public List<Order> RecentOrders { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            // RBAC (Role-Based Access Control) Güvenlik Katmanı: 
            // Sadece üst düzey yöneticilerin (Müdür/Yönetici) finansal verilere erişimi sağlanır.
            var role = HttpContext.Session.GetString("UserRole");

            // Kimlik Doğrulama (Authentication) Kontrolü: Yetkisiz (anonim) erişimler logine yönlendirilir.
            if (string.IsNullOrEmpty(role))
            {
                return RedirectToPage("/Account/Login");
            }

            // Yetki İhlali Yönetimi (Authorization Breach): Finansal raporlama yetkisi olmayan 
            // personelin (Garson, Kasiyer vb.) oturumu sonlandırılır ve güvenlik mesajı fırlatılır.
            if (role != "Müdür" && role != "Yönetici")
            {
                HttpContext.Session.Remove("UserRole");
                HttpContext.Session.Remove("UserId");
                TempData["ErrorMessage"] = "Güvenlik İhlali: Finansal Raporlara sadece Müdür ve Yöneticiler erişebilir!";
                return RedirectToPage("/Account/Login");
            }

            var today = DateTime.Today;
            var yesterday = DateTime.Today.AddDays(-1);

            // 1. Günlük Bilanço (Daily Ledger) ve Veri Kümeleme (Data Aggregation): 
            // Sadece tahsilatı yapılmış (Status == "Tamamlandı") siparişler (Realized Revenue) hesaplamaya dahil edilir.
            var todayOrders = await _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .Where(o => o.OrderDate >= today && o.Status == "Tamamlandı")
                .ToListAsync();

            DailyRevenue = todayOrders.SelectMany(o => o.OrderDetails).Sum(od => od.Quantity * od.UnitPrice);

            // Brüt Kâr (Gross Profit) Marjı Hesaplaması: 
            // Toplam satış fiyatından, birim maliyetler (COGS - Cost of Goods Sold) çıkarılarak anlık net kâr elde edilir.
            DailyProfit = todayOrders.SelectMany(o => o.OrderDetails)
                .Sum(od => od.Quantity * (od.UnitPrice - (od.Product?.Cost ?? 0)));

            TotalOrdersCount = todayOrders.Count;

            // 2. Tarihsel Veri Analizi (Historical Data): 
            // Bir önceki günün kapanış bakiyesi LINQ SumAsync ile asenkron olarak veritabanı seviyesinde hesaplanır.
            YesterdayClosing = await _context.OrderDetails
                .Where(od => od.Order.OrderDate >= yesterday && od.Order.OrderDate < today && od.Order.Status == "Tamamlandı")
                .SumAsync(od => (decimal?)(od.Quantity * od.UnitPrice)) ?? 0;

            // 3. Kümülatif Nakit Akışı (Cumulative Cash Flow): 
            // İşletmenin açılışından bu yana elde edilen toplam tahsilat (Ana Kasa).
            TotalCashInHand = await _context.OrderDetails
                .Where(od => od.Order.Status == "Tamamlandı")
                .SumAsync(od => (decimal?)(od.Quantity * od.UnitPrice)) ?? 0;

            // 4. Denetim İzi (Audit Trail) ve Son İşlemler: 
            // Sistemdeki son hareketler descending (azalan) sırayla çekilir. Take(15) ile bellek kullanımı (Memory Allocation) optimize edilmiştir.
            RecentOrders = await _context.Orders
                .Include(o => o.Employee)
                .OrderByDescending(o => o.OrderDate)
                .Take(15)
                .ToListAsync();

            return Page();
        }
    }
}