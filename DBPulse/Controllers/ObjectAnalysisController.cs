using System.Globalization;
using DBPulse.Filters;
using DBPulse.Models.ObjectAnalysis;
using DBPulse.Services;
using Microsoft.AspNetCore.Mvc;

namespace DBPulse.Controllers;

[SessionAuthorize]
public class ObjectAnalysisController : Controller
{
    private const int MaxRangeDays = 7;
    private const string InputDateFormat = "yyyy-MM-dd";

    [HttpGet]
    public IActionResult Index()
    {
        var today = DateTime.Today;
        var model = new ObjectAnalysisViewModel
        {
            Databases = DummyDataProvider.Databases,
            EndDate = today.AddDays(-1).ToString(InputDateFormat, CultureInfo.InvariantCulture),
            StartDate = today.AddDays(-4).ToString(InputDateFormat, CultureInfo.InvariantCulture)
        };

        return View(model);
    }

    [HttpGet]
    public JsonResult GetSchemas(string dbName)
    {
        List<KeyValuePair<string, string>> schemas = DummyDataProvider.GetSchemas(dbName);
        return Json(schemas);
    }

    [HttpGet]
    public JsonResult GetObjects(string dbName, string schemaId)
    {
        List<KeyValuePair<string, string>> objects = DummyDataProvider.GetObjects(dbName, schemaId);
        return Json(objects);
    }

    [HttpGet]
    public JsonResult GetUsageStatsByHour(string dbName, string objectId, string startDate, string endDate)
    {
        var rangeError = ValidateDateRange(startDate, endDate, out var start, out var end);
        if (rangeError != null)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(new { returnMessage = rangeError });
        }

        var stats = DummyDataProvider.GetUsageStats(dbName, objectId, start, end);

        return Json(new
        {
            stats.AllUsageStats,
            stats.UsageStatsForSelect,
            stats.UsageStatsForInsert,
            stats.UsageStatsForUpdate,
            stats.UsageStatsForDelete
        });
    }

    /// <summary>Tarih aralığını doğrular; geçersizse kullanıcıya gösterilecek mesajı döner.</summary>
    private static string? ValidateDateRange(string? startDate, string? endDate, out DateTime start, out DateTime end)
    {
        end = default;
        if (!TryParseDate(startDate, out start) || !TryParseDate(endDate, out end))
        {
            return "Geçerli bir başlangıç ve bitiş tarihi giriniz.";
        }

        if (start > end)
        {
            return "Başlangıç tarihi bitiş tarihinden sonra olamaz.";
        }

        if ((end - start).TotalDays > MaxRangeDays)
        {
            return $"Seçilebilecek en geniş tarih aralığı {MaxRangeDays} gündür.";
        }

        return null;
    }

    private static bool TryParseDate(string? value, out DateTime date) =>
        DateTime.TryParseExact(value, InputDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
