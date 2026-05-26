# ☕ CafeSuiteERP

**CafeSuiteERP**, modern kafe ve restoran işletmeleri için geliştirilmiş, uçtan uca operasyonel yönetim sağlayan kurumsal bir ERP (Enterprise Resource Planning) çözümüdür. Proje, yüksek performanslı veritabanı yönetimi ve rol tabanlı erişim kontrolü (RBAC) prensipleriyle optimize edilmiştir.

##  Temel Modüller ve Özellikler

- **Yönetim Paneli:** Ürün yönetimi, stok takibi ve kritik eşik uyarı sistemleri.
- **KDS (Mutfak Ekranı):** Anlık sipariş akışı, hazırlık durum takibi ve "Sıfır Hata" hedefli mutfak operasyonları.
- **Finansal Analiz:** Günlük ciro, net kâr hesaplaması (COGS - Maliyet Yönetimi) ve tarihsel veri raporlama.
- **Satış ve Kasa:** Dinamik sepet yönetimi, masa bazlı adisyon birleştirme ve stok senkronizasyonu.
- **Güvenlik:** Role-Based Access Control (RBAC), Session tabanlı oturum yönetimi ve XSS korumalı veri güvenliği.

##  Teknik Altyapı (Tech Stack)

| Katman | Teknoloji |
| :--- | :--- |
| **Backend** | C#, ASP.NET Core Razor Pages |
| **Veritabanı** | MSSQL, Entity Framework Core (ORM) |
| **Frontend** | Bootstrap 5, JavaScript (AJAX), SweetAlert2 |
| **Mimari** | Layered Architecture (Katmanlı Mimari) |

##  Mimari Yaklaşım

Proje, **"Single Source of Truth"** prensibiyle tasarlanmıştır. Veritabanı sorguları; performans darboğazlarını engellemek adına `Eager Loading` ve yüksek trafikli anlar için `Raw SQL` optimizasyonları ile desteklenmiştir. 

- **Concurrency Control:** Stok yönetiminde veri tutarsızlığını önlemek için veritabanı seviyesinde `Atomic` güncellemeler.
- **Security:** "Principle of Least Privilege" (En az ayrıcalık prensibi) ile personelin yalnızca kendi yetki alanındaki modüllere erişimi.

---
*Geliştirici: Ahmet Yakut*
