using System.Globalization;
using DBPulse.Filters;
using DBPulse.Models.ObjectAnalysis;
using DBPulse.Models.SchemaAnalysis;
using DBPulse.Services;
using Microsoft.AspNetCore.Mvc;

namespace DBPulse.Controllers;

[SessionAuthorize]
public class SchemaAnalysisController : Controller
{
    private const int MaxRangeDays = 7;
    private const string InputDateFormat = "yyyy-MM-dd";

    [HttpGet]
    public IActionResult Index()
    {
        var today = DateTime.Today;
        var model = new SchemaAnalysisIndexViewModel
        {
            Databases = DummyDataProvider.Databases,
            DmlType = DummyDataProvider.DmlTypes[0],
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
    public JsonResult GetUsageStatsByHour(string dbName, string schemaId, string dmlType, string startDate, string endDate)
    {
        if (string.IsNullOrWhiteSpace(dbName) || string.IsNullOrWhiteSpace(schemaId))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(new { returnMessage = "Lütfen database ve şema seçiniz." });
        }

        if (!DummyDataProvider.DmlTypes.Contains(dmlType, StringComparer.OrdinalIgnoreCase))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(new { returnMessage = "Geçerli bir DML tipi seçiniz." });
        }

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

        List<DailyObjectStatsDto> UsageStats = DummyDataProvider.GetSchemaUsageStats(dbName, schemaId, dmlType, start, end);

        return Json(new
        {
            UsageStats
        });
    }

    private static bool TryParseDate(string? value, out DateTime date) =>
        DateTime.TryParseExact(value, InputDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
