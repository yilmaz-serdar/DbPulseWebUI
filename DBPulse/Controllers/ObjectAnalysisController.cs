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
        if (!TryParseDate(startDate, out var start) || !TryParseDate(endDate, out var end))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(new { returnMessage = "Geçerli bir başlangıç ve bitiş tarihi giriniz." });
        }

        if (start > end)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(new { returnMessage = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });
        }

        if ((end - start).TotalDays > MaxRangeDays)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(new { returnMessage = $"Seçilebilecek en geniş tarih aralığı {MaxRangeDays} gündür." });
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

    private static bool TryParseDate(string? value, out DateTime date) =>
        DateTime.TryParseExact(value, InputDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
