using DBPulse.Filters;
using DBPulse.Models.Management;
using DBPulse.Services;
using Microsoft.AspNetCore.Mvc;

namespace DBPulse.Controllers;

/// <summary>Yönetim Paneli: yalnızca IsManager = true olan kullanıcılar erişebilir.</summary>
[ManagerAuthorize]
public class ManagementController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var model = new ManagementIndexModel
        {
            Databases = DummyDataProvider.GetMonitoredDatabaseOptions(),
            Database = string.Empty, // HEPSİ
            Status = string.Empty    // HEPSİ
        };

        return View(model);
    }

    /// <summary>database: ID, status: Y/N. Boş değer "HEPSİ" anlamına gelir.</summary>
    [HttpGet]
    public JsonResult GetDatabases(string? database, string? status)
    {
        IEnumerable<MonitoredDatabase> databases = DummyDataProvider.GetMonitoredDatabases(database, status);
        return Json(databases);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public JsonResult AddDatabase(MonitoredDatabase request)
    {
        var error = Validate(request, isNew: true)
                    ?? DummyDataProvider.AddMonitoredDatabase(Normalize(request));

        return Json(new { IsSuccess = error == null, ErrorMessage = error ?? string.Empty });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public JsonResult UpdateDatabase(MonitoredDatabase request)
    {
        var error = Validate(request, isNew: false)
                    ?? DummyDataProvider.UpdateMonitoredDatabase(Normalize(request));

        return Json(new { IsSuccess = error == null, ErrorMessage = error ?? string.Empty });
    }

    private static MonitoredDatabase Normalize(MonitoredDatabase request)
    {
        request.HostName = request.HostName?.Trim() ?? string.Empty;
        request.ServiceName = request.ServiceName?.Trim().ToUpperInvariant() ?? string.Empty;
        request.OcpPathU = request.OcpPathU?.Trim() ?? string.Empty;
        request.OcpPathP = request.OcpPathP?.Trim() ?? string.Empty;
        request.IsEnabled = request.IsEnabled?.Trim().ToUpperInvariant() ?? string.Empty;
        return request;
    }

    /// <summary>Tüm alanlar zorunludur. Güncellemede Service Name değiştirilemediği için kontrol edilmez.</summary>
    private static string? Validate(MonitoredDatabase? request, bool isNew)
    {
        if (request == null)
        {
            return "Geçersiz istek.";
        }

        if (!isNew && string.IsNullOrWhiteSpace(request.Id))
        {
            return "Güncellenecek kaydın ID bilgisi bulunamadı.";
        }

        if (isNew && string.IsNullOrWhiteSpace(request.ServiceName)) return "Service Name alanı zorunludur.";
        if (string.IsNullOrWhiteSpace(request.HostName)) return "Host Name alanı zorunludur.";
        if (request.Port <= 0) return "Port 1 ile 32767 arasında bir sayı olmalıdır.";
        if (string.IsNullOrWhiteSpace(request.OcpPathU)) return "User Secret alanı zorunludur.";
        if (string.IsNullOrWhiteSpace(request.OcpPathP)) return "Password Secret alanı zorunludur.";
        if (request.ConnectionTimeoutSec <= 0) return "Connection Timeout 1 ile 32767 arasında bir sayı olmalıdır.";
        if (request.CommandTimeoutSec <= 0) return "Command Timeout 1 ile 32767 arasında bir sayı olmalıdır.";

        var status = request.IsEnabled?.Trim().ToUpperInvariant();
        if (status != DummyDataProvider.StatusEnabled && status != DummyDataProvider.StatusDisabled)
        {
            return "Lütfen geçerli bir durum seçiniz.";
        }

        return null;
    }
}
