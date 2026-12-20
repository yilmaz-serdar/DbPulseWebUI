using DBPulse.Models.ObjectAnalysis;

namespace DBPulse.Services;

/// <summary>
/// Gerçek Oracle bağlantısı yerine önyüzü beslemek için kullanılan sahte (dummy) veri kaynağı.
/// Aynı parametrelerle her çağrıda aynı veriyi üretir.
/// </summary>
public static partial class DummyDataProvider
{
    public const int SlotMinutes = 20;

    public static readonly List<KeyValuePair<string, string>> Databases = new()
    {
        new("128", "PATM_PRD"),
        new("134", "PEFT_PRD"),
        new("345", "PHVL_PRD"),
    };

    /// <summary>Şema analizi DML tipi seçenekleri (ilk eleman varsayılan).</summary>
    public static readonly string[] DmlTypes = { "ALL", "SELECT", "INSERT", "UPDATE", "DELETE" };

    // Anahtar: veritabanı adı. PHVL_PRD için bilerek şema tanımlanmadı (uyarı senaryosu).
    private static readonly Dictionary<string, List<KeyValuePair<string, string>>> SchemasByDb =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["PATM_PRD"] = new() { new("1", "PATM"), new("2", "PEFT"), new("3", "PCARD") },
            ["PEFT_PRD"] = new() { new("4", "PEFT"), new("5", "PSWIFT"), new("6", "PAUDIT") },
            ["PHVL_PRD"] = new(),
        };

    // Anahtar: şema ID. 6 (PAUDIT) için bilerek obje tanımlanmadı (uyarı senaryosu).
    private static readonly Dictionary<string, List<KeyValuePair<string, string>>> ObjectsBySchema = new()
    {
        ["1"] = new() { new("1", "CUSTOMER"), new("2", "ACCOUNT"), new("3", "ATM_TRANSACTION") },
        ["2"] = new() { new("4", "EFT_ORDER"), new("5", "EFT_LOG") },
        ["3"] = new() { new("6", "CARD"), new("7", "CARD_LIMIT"), new("8", "CARD_STATEMENT") },
        ["4"] = new() { new("9", "EFT_ORDER"), new("10", "EFT_STATUS") },
        ["5"] = new() { new("11", "SWIFT_MESSAGE"), new("12", "SWIFT_ARCHIVE") },
        ["6"] = new(),
    };

    public static List<KeyValuePair<string, string>> GetSchemas(string? dbName) =>
        dbName != null && SchemasByDb.TryGetValue(dbName, out var list)
            ? list
            : new List<KeyValuePair<string, string>>();

    public static List<KeyValuePair<string, string>> GetObjects(string? dbName, string? schemaId) =>
        schemaId != null && ObjectsBySchema.TryGetValue(schemaId, out var list)
            ? list
            : new List<KeyValuePair<string, string>>();

    /// <summary>
    /// startDate - endDate arasındaki her gün için 20 dakikalık periyotlarda
    /// SELECT/INSERT/UPDATE/DELETE adetlerini üretir. ALL = dört tipin toplamı.
    /// </summary>
    public static UsageStatsResult GetUsageStats(string? dbName, string? objectId, DateTime startDate, DateTime endDate)
    {
        var result = new UsageStatsResult();
        // string.GetHashCode her çalıştırmada değişir; tutarlı veri için sabit bir hash kullanılır.
        var seedBase = StableHash($"{dbName}|{objectId}");

        for (var day = startDate.Date; day <= endDate.Date; day = day.AddDays(1))
        {
            var random = new Random(seedBase ^ (day.DayOfYear * 7919));
            var dateText = day.ToString("dd.MM.yyyy");
            var weekendFactor = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0.45 : 1.0;

            var all = new DailyObjectStatsDto { Date = dateText };
            var select = new DailyObjectStatsDto { Date = dateText };
            var insert = new DailyObjectStatsDto { Date = dateText };
            var update = new DailyObjectStatsDto { Date = dateText };
            var delete = new DailyObjectStatsDto { Date = dateText };

            for (var minute = 0; minute < 24 * 60; minute += SlotMinutes)
            {
                var time = $"{minute / 60:00}.{minute % 60:00}";
                var load = DailyLoadCurve(minute / 60.0) * weekendFactor;

                long s = Scale(4200, load, random);
                long i = Scale(900, load, random);
                long u = Scale(650, load, random);
                long d = Scale(120, load, random);

                select.HourlyObjectStats.Add(new HourlyObjectStatsDto { Time = time, Count = s });
                insert.HourlyObjectStats.Add(new HourlyObjectStatsDto { Time = time, Count = i });
                update.HourlyObjectStats.Add(new HourlyObjectStatsDto { Time = time, Count = u });
                delete.HourlyObjectStats.Add(new HourlyObjectStatsDto { Time = time, Count = d });
                all.HourlyObjectStats.Add(new HourlyObjectStatsDto { Time = time, Count = s + i + u + d });
            }

            result.AllUsageStats.Add(all);
            result.UsageStatsForSelect.Add(select);
            result.UsageStatsForInsert.Add(insert);
            result.UsageStatsForUpdate.Add(update);
            result.UsageStatsForDelete.Add(delete);
        }

        return result;
    }

    /// <summary>
    /// Şema genelindeki (şemadaki tüm objelerin toplamı) kullanımı seçilen DML tipine göre döner.
    /// Obje bazlı üretimle aynı eğriyi kullanır; şema toplamı olduğu için adetler daha yüksektir.
    /// </summary>
    public static List<DailyObjectStatsDto> GetSchemaUsageStats(string? dbName, string? schemaId, string? dmlType, DateTime startDate, DateTime endDate)
    {
        var stats = GetUsageStats(dbName, $"schema:{schemaId}", startDate, endDate);
        var days = (dmlType ?? "ALL").ToUpperInvariant() switch
        {
            "SELECT" => stats.UsageStatsForSelect,
            "INSERT" => stats.UsageStatsForInsert,
            "UPDATE" => stats.UsageStatsForUpdate,
            "DELETE" => stats.UsageStatsForDelete,
            _ => stats.AllUsageStats
        };

        const int schemaFactor = 6;
        foreach (var slot in days.SelectMany(d => d.HourlyObjectStats))
        {
            slot.Count *= schemaFactor;
        }

        return days;
    }

    // Gece düşük, mesai saatlerinde (10:00 ve 15:00 civarı) yüksek yük.
    private static double DailyLoadCurve(double hour)
    {
        var morning = Math.Exp(-Math.Pow(hour - 10.5, 2) / 6);
        var afternoon = Math.Exp(-Math.Pow(hour - 15, 2) / 5) * 0.9;
        var batch = Math.Exp(-Math.Pow(hour - 2, 2) / 0.8) * 0.5; // gece batch işleri
        return 0.08 + morning + afternoon + batch;
    }

    private static long Scale(int baseValue, double load, Random random) =>
        (long)Math.Max(0, baseValue * load * (0.8 + random.NextDouble() * 0.4));

    internal static int StableHash(string text)
    {
        unchecked
        {
            var hash = 23;
            foreach (var c in text)
            {
                hash = hash * 31 + c;
            }
            return hash & 0x7fffffff;
        }
    }
}

public class UsageStatsResult
{
    public List<DailyObjectStatsDto> AllUsageStats { get; } = new();
    public List<DailyObjectStatsDto> UsageStatsForSelect { get; } = new();
    public List<DailyObjectStatsDto> UsageStatsForInsert { get; } = new();
    public List<DailyObjectStatsDto> UsageStatsForUpdate { get; } = new();
    public List<DailyObjectStatsDto> UsageStatsForDelete { get; } = new();
}
