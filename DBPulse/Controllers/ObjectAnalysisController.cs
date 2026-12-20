using System.Globalization;
using DBPulse.Filters;
using DBPulse.Models.ObjectAnalysis;
using DBPulse.Services;
using DBPulse.Services.Excel;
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

    /// <summary>
    /// Seçili tarih aralığındaki kullanım verisini Excel'e aktarır.
    /// Sayfalar: ALL, SELECT, INSERT, UPDATE (her satır: tarih, 20 dk'lık periyot, adet).
    /// </summary>
    [HttpGet]
    public IActionResult ExportUsageStats(string dbName, string schemaId, string objectId, string startDate, string endDate)
    {
        var rangeError = ValidateDateRange(startDate, endDate, out var start, out var end);
        if (rangeError != null)
        {
            return BadRequest(rangeError);
        }

        var stats = DummyDataProvider.GetUsageStats(dbName, objectId, start, end);

        var sheets = new List<XlsxSheet>
        {
            BuildUsageSheet("ALL", stats.AllUsageStats),
            BuildUsageSheet("SELECT", stats.UsageStatsForSelect),
            BuildUsageSheet("INSERT", stats.UsageStatsForInsert),
            BuildUsageSheet("UPDATE", stats.UsageStatsForUpdate)
        };

        var objectName = DummyDataProvider.GetObjects(dbName, schemaId)
            .FirstOrDefault(o => o.Key == objectId).Value ?? objectId;
        var fileName = $"KullanimAnalizi_{dbName}_{objectName}_{start:yyyyMMdd}-{end:yyyyMMdd}.xlsx";

        return File(XlsxWriter.Write(sheets), XlsxWriter.ContentType, fileName);
    }

    private static XlsxSheet BuildUsageSheet(string type, List<DailyObjectStatsDto> days)
    {
        var sheet = new XlsxSheet(type);
        sheet.Columns.Add(new XlsxColumn("TARİH", 14));
        sheet.Columns.Add(new XlsxColumn("SAAT", 10));
        sheet.Columns.Add(new XlsxColumn("ADET", 14));

        foreach (var day in days)
        {
            object date = DateTime.TryParseExact(day.Date, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate)
                ? parsedDate
                : day.Date;

            foreach (var slot in day.HourlyObjectStats)
            {
                // Periyot "HH.mm" biçiminde gelir; Excel'de gerçek saat değeri olarak yazılır.
                object time = TimeSpan.TryParseExact(slot.Time, @"hh\.mm", CultureInfo.InvariantCulture, out var parsedTime)
                    ? parsedTime
                    : slot.Time;

                sheet.Rows.Add(new[] { date, time, (object)slot.Count });
            }
        }

        return sheet;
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
