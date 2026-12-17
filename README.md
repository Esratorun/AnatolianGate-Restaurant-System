# AnatolianGate Restoran Sistemi

ASP.NET Core MVC ile geliştirilmiş restoran tanıtım ve yönetim web uygulaması. Ekip çalışmasıdır.

## Özellikler

**Ziyaretçi tarafı**
- Menü, aşçılar ve restoranın hikâyesi sayfaları
- Online rezervasyon ve e-posta ile rezervasyon sorgulama
- İletişim formu

**Yönetim paneli** (`Areas/Admin`, giriş gerektirir)
- Ürün, kategori, aşçı ve masa yönetimi
- Rezervasyon, müşteri ve mesaj takibi
- Özet ekranı (dashboard)

## Teknolojiler

- C#, ASP.NET Core MVC (.NET 10)
- Entity Framework Core, SQL Server
- Cookie tabanlı kimlik doğrulama

## Kurulum

1. .NET 10 SDK ve SQL Server kurulu olmalı.
2. Depoyu klonlayın.
3. Proje kökünde `appsettings.json` oluşturun (bu dosya Git'e eklenmez):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=RestoranDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

4. Veritabanını oluşturup uygulamayı çalıştırın:

```bash
dotnet tool restore
dotnet ef database update
dotnet run
```

5. İlk girişten sonra varsayılan yönetici şifresini hemen değiştirin.

> Bu proje eğitim amaçlıdır. Canlı ortamda kullanmadan önce parola özetleme ve güvenli parola sıfırlama eklenmelidir.
