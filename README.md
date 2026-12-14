# DB Pulse

Oracle veritabanlarındaki `v$sql` verisini 20 dakikalık periyotlarla analiz eden uygulamanın önyüzü
(ASP.NET Core MVC, .NET 8). Bu aşamada controller'lar dummy veri döner.

## Çalıştırma

```bash
cd DBPulse
dotnet run
```

## Dummy giriş

- Herhangi bir sicil ve şifre ile giriş yapılabilir.
- `0000` sicili her zaman "Sicil veya şifre hatalı" döner (hata senaryosu).

## Dummy veri senaryoları

- `PHVL_PRD` veritabanının şeması yoktur ("şema bulunamadı" uyarısı).
- `PEFT_PRD` > `PAUDIT` şemasının objesi yoktur ("obje bulunamadı" uyarısı).

## Yapı

- `Controllers/LoginController.cs`: Index, Authenticate (POST), Logout
- `Controllers/ObjectAnalysisController.cs`: Index, GetSchemas, GetObjects, GetUsageStatsByHour
- `Filters/SessionAuthorizeAttribute.cs`: session yoksa Login'e yönlendirir (Ajax'ta 401)
- `Services/DummyDataProvider.cs`: sahte veri kaynağı
- `wwwroot/page/{Controller}/{Action}.css|js`: sayfaya özel dosyalar; layout bunları otomatik yükler
- `wwwroot/css/site.css`, `wwwroot/js/site.js`: ortak tema ve kalp ritmi loading
