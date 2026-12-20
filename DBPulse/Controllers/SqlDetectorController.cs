using System.Globalization;
using DBPulse.Filters;
using DBPulse.Models.SqlDetector;
using DBPulse.Services;
using Microsoft.AspNetCore.Mvc;

namespace DBPulse.Controllers;

[SessionAuthorize]
public class SqlDetectorController : Controller
{
    private const string InputDateFormat = "yyyy-MM-dd";

    [HttpGet]
    public IActionResult Index()
    {
        var today = DateTime.Today;
        var model = new SqlDetectorIndexViewModel
        {
            Databases = DummyDataProvider.Databases,
            DmlType = DummyDataProvider.DmlTypes[0],
            EndDate = today.ToString(InputDateFormat, CultureInfo.InvariantCulture),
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

    /// <summary>
    /// Seçilen tarih aralığında ilk defa çalışmış sorguları döner.
    /// objectId, dmlType ve sqlId opsiyonel filtrelerdir.
    /// </summary>
    [HttpGet]
    public JsonResult GetObjectsCreated(string dbName, string schemaId, string startDate, string endDate,
        string? objectId = null, string? dmlType = null, string? sqlId = null)
    {
        if (string.IsNullOrWhiteSpace(dbName) || string.IsNullOrWhiteSpace(schemaId))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(new { returnMessage = "Lütfen database ve şema seçiniz." });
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

        IEnumerable<DatabaseObject> objects = DummyDataProvider.GetObjectsCreated(dbName, schemaId, start, end, objectId, dmlType, sqlId);
        return Json(objects);
    }

    [HttpGet]
    public JsonResult GetSqlPerformanceStats(string dbName, string sqlId)
    {
        IEnumerable<SqlPerformanceStats> stats = DummyDataProvider.GetSqlPerformanceStats(dbName, sqlId);
        return Json(stats);
    }

    [HttpGet]
    public JsonResult GetExplainPlan(string dbName, string sqlId)
    {
        ExplainPlanResult plan = DummyDataProvider.GetExplainPlan(dbName, sqlId);
        return Json(plan);
    }

    [HttpGet]
    public JsonResult GetMachines(string dbName, string sqlId)
    {
        IEnumerable<string> machines = DummyDataProvider.GetMachines(dbName, sqlId);
        return Json(machines);
    }

    [HttpGet]
    public JsonResult GetPlanHashValues(string dbName, string sqlId)
    {
        IEnumerable<string> planHashValues = DummyDataProvider.GetPlanHashValues(dbName, sqlId);
        return Json(planHashValues);
    }

    [HttpGet]
    public JsonResult GetSqlText(string dbName, string sqlId)
    {
        string sqlText = DummyDataProvider.GetSqlText(dbName, sqlId);
        return Json(sqlText);
    }

    private static bool TryParseDate(string? value, out DateTime date) =>
        DateTime.TryParseExact(value, InputDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
