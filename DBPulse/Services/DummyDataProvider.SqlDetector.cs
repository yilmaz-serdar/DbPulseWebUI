using System.Collections.Concurrent;
using System.Globalization;
using DBPulse.Models.SqlDetector;

namespace DBPulse.Services;

/// <summary>
/// SQL Dedektör sayfası için sahte (dummy) veriler.
/// Aynı parametrelerle her çağrıda aynı veriyi üretir.
/// </summary>
public static partial class DummyDataProvider
{
    private const string SqlIdAlphabet = "0123456789abcdfghjkmnpqrsuvwxyz"; // Oracle sql_id karakter kümesi
    private const int MaxDetectorDays = 3 * 366; // Dummy veri üretimini makul boyutta tutmak için

    private static readonly string[] Machines =
    {
        "APPSRV-PRD-01", "APPSRV-PRD-02", "BATCH-PRD-01", "WEBAPI-PRD-03",
        "ETL-PRD-01", "REPORT-PRD-02", "MOBILE-API-PRD-01", "JOBSRV-PRD-04"
    };

    // GetObjectsCreated ile üretilen sorguların detayları (detay ekranında tutarlı veri göstermek için)
    private static readonly ConcurrentDictionary<string, DetectedSql> DetectedSqls = new(StringComparer.OrdinalIgnoreCase);

    private sealed record DetectedSql(string DbName, string SchemaName, string ObjectName, string JoinObjectName, string DmlType, DateTime CreatedAt);

    /// <summary>startDate - endDate arasında ilk defa çalışmış sorguları üretir.</summary>
    public static IEnumerable<DatabaseObject> GetObjectsCreated(string dbName, string schemaId, DateTime startDate, DateTime endDate,
        string? objectId, string? dmlType, string? sqlId)
    {
        var objects = GetObjects(dbName, schemaId);
        var schemaName = GetSchemas(dbName).FirstOrDefault(s => s.Key == schemaId).Value;
        var result = new List<DatabaseObject>();
        if (objects.Count == 0 || schemaName == null)
        {
            return result;
        }

        var now = DateTime.Now;
        var from = startDate.Date < now.Date.AddDays(-MaxDetectorDays) ? now.Date.AddDays(-MaxDetectorDays) : startDate.Date;
        var to = endDate.Date > now.Date ? now.Date : endDate.Date;

        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var random = new Random(StableHash($"{dbName}|{schemaId}|{day:yyyyMMdd}"));
            var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var count = weekend ? random.Next(2, 6) : random.Next(7, 16);

            for (var i = 0; i < count; i++)
            {
                var obj = objects[random.Next(objects.Count)];
                var joinObj = objects[random.Next(objects.Count)];
                var dml = PickDmlType(random);
                var createdAt = day.AddMinutes(random.Next(0, 24 * 60)).AddSeconds(random.Next(60));
                var id = MakeSqlId(random);

                // Rastgele dizinin filtreden bağımsız kalması için kayıt önce üretilir, sonra filtrelenir
                if (createdAt > now || (!string.IsNullOrEmpty(objectId) && obj.Key != objectId))
                {
                    continue;
                }

                DetectedSqls[id] = new DetectedSql(dbName, schemaName, obj.Value, joinObj.Value, dml, createdAt);

                result.Add(new DatabaseObject
                {
                    Id = $"{day:yyyyMMdd}{i:00}",
                    SchemaId = schemaId,
                    SqlId = id,
                    ObjectName = obj.Value,
                    DmlType = dml,
                    CreatedAt = createdAt.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture)
                });
            }
        }

        IEnumerable<DatabaseObject> filtered = result;
        if (!string.IsNullOrWhiteSpace(dmlType) && !dmlType.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(o => o.DmlType.Equals(dmlType, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(sqlId))
        {
            filtered = filtered.Where(o => o.SqlId.Contains(sqlId.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        return filtered
            .OrderByDescending(o => DateTime.ParseExact(o.CreatedAt, "dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture))
            .ToList();
    }

    public static IEnumerable<SqlPerformanceStats> GetSqlPerformanceStats(string? dbName, string? sqlId)
    {
        var sql = GetDetectedSql(dbName, sqlId);
        var random = new Random(StableHash($"stats|{sqlId}"));
        var planHashes = GetPlanHashValues(dbName, sqlId).ToList();
        var profile = random.Next(3) == 0 ? $"SYS_SQLPROF_{random.NextInt64(0x10000000000000, 0xFFFFFFFFFFFFFF):x}" : string.Empty;
        var baseExecutions = sql.DmlType == "SELECT" ? 900 : 250;

        // İlk görüldüğü andan itibaren saatlik AWR snapshot'ları (en yeni en üstte, en fazla 72 adet)
        var firstSnap = new DateTime(sql.CreatedAt.Year, sql.CreatedAt.Month, sql.CreatedAt.Day, sql.CreatedAt.Hour, 0, 0);
        var snaps = new List<SqlPerformanceStats>();
        for (var begin = firstSnap; begin.AddHours(1) <= DateTime.Now && snaps.Count < 72; begin = begin.AddHours(1))
        {
            var load = DailyLoadCurve(begin.Hour + .5);
            var executions = (long)Math.Max(1, baseExecutions * load * (0.6 + random.NextDouble() * 0.8));
            var buffersPerExec = sql.DmlType == "SELECT" ? 40 + random.Next(80) : 8 + random.Next(20);
            var rowsPerExec = sql.DmlType == "SELECT" ? 1 + random.Next(25) : 1;
            var elapsedSec = executions * (0.0008 + random.NextDouble() * 0.004);

            snaps.Add(new SqlPerformanceStats
            {
                InstanceId = (1 + random.Next(2)).ToString(CultureInfo.InvariantCulture),
                BeginTime = begin.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                EndTime = begin.AddHours(1).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                SchemaName = sql.SchemaName,
                PlanHashValue = planHashes[random.Next(planHashes.Count)],
                Buffer = (executions * buffersPerExec).ToString(CultureInfo.InvariantCulture),
                Elapsed = elapsedSec.ToString("0.000", CultureInfo.InvariantCulture),
                RowDelta = (executions * rowsPerExec).ToString(CultureInfo.InvariantCulture),
                ExecutionsDelta = executions.ToString(CultureInfo.InvariantCulture),
                SqlProfile = profile
            });
        }

        snaps.Reverse();
        return snaps;
    }

    public static ExplainPlanResult GetExplainPlan(string? dbName, string? sqlId)
    {
        var result = new ExplainPlanResult
        {
            Headers = new() { "Id", "Operation", "Name", "Rows", "Bytes", "Cost (%CPU)", "Time" }
        };

        // Bazı sorgular için plan bulunamaması senaryosu
        if (StableHash($"plan|{sqlId}") % 9 == 0)
        {
            return result;
        }

        var sql = GetDetectedSql(dbName, sqlId);
        var random = new Random(StableHash($"plan|{sqlId}"));
        var obj = sql.ObjectName;
        var join = sql.JoinObjectName;

        var steps = sql.DmlType switch
        {
            "INSERT" => new List<(int Depth, string Op, string Name)>
            {
                (0, "INSERT STATEMENT", ""),
                (1, "LOAD TABLE CONVENTIONAL", obj),
            },
            "UPDATE" => new()
            {
                (0, "UPDATE STATEMENT", ""),
                (1, "UPDATE", obj),
                (2, "PARTITION RANGE SINGLE", ""),
                (3, "INDEX RANGE SCAN", $"{obj}_IX1"),
            },
            "DELETE" => new()
            {
                (0, "DELETE STATEMENT", ""),
                (1, "DELETE", obj),
                (2, "PARTITION RANGE ITERATOR", ""),
                (3, "TABLE ACCESS FULL", obj),
            },
            _ => new()
            {
                (0, "SELECT STATEMENT", ""),
                (1, "SORT ORDER BY", ""),
                (2, "NESTED LOOPS", ""),
                (3, "NESTED LOOPS", ""),
                (4, "PARTITION RANGE SINGLE", ""),
                (5, "TABLE ACCESS BY LOCAL INDEX ROWID BATCHED", obj),
                (6, "INDEX RANGE SCAN", $"{obj}_IX1"),
                (4, "INDEX UNIQUE SCAN", $"{join}_PK"),
                (3, "TABLE ACCESS BY INDEX ROWID", join),
            }
        };

        for (var i = 0; i < steps.Count; i++)
        {
            var (depth, op, name) = steps[i];
            var rows = i == 0 && sql.DmlType != "SELECT" ? 1 : random.Next(1, 500);
            var bytes = rows * random.Next(40, 420);
            var cost = Math.Max(1, (steps.Count - i) * random.Next(2, 9));
            result.Data.Add(new Dictionary<string, object?>
            {
                ["Id"] = i,
                ["Operation"] = new string(' ', depth) + op,
                ["Name"] = name,
                ["Rows"] = i == 0 ? "" : rows.ToString(CultureInfo.InvariantCulture),
                ["Bytes"] = i == 0 ? "" : FormatBytes(bytes),
                ["Cost (%CPU)"] = $"{cost} ({random.Next(0, 20)})",
                ["Time"] = $"00:00:{Math.Max(1, cost / 10):00}"
            });
        }

        return result;
    }

    public static IEnumerable<string> GetMachines(string? dbName, string? sqlId)
    {
        var random = new Random(StableHash($"machine|{dbName}|{sqlId}"));
        return Machines.OrderBy(_ => random.Next()).Take(random.Next(1, 5)).OrderBy(m => m).ToList();
    }

    public static IEnumerable<string> GetPlanHashValues(string? dbName, string? sqlId)
    {
        var random = new Random(StableHash($"phv|{sqlId}"));
        var count = random.Next(10) < 6 ? 1 : random.Next(2, 4);
        return Enumerable.Range(0, count)
            .Select(_ => random.NextInt64(100_000_000, 4_294_967_295).ToString(CultureInfo.InvariantCulture))
            .Distinct()
            .ToList();
    }

    /// <summary>Formatlanmamış (tek satır) SQL metni döner; formatlama önyüzde yapılır.</summary>
    public static string GetSqlText(string? dbName, string? sqlId)
    {
        var sql = GetDetectedSql(dbName, sqlId);
        var s = sql.SchemaName.ToLowerInvariant();
        var o = sql.ObjectName.ToLowerInvariant();
        var j = sql.JoinObjectName.ToLowerInvariant();
        var variant = StableHash($"text|{sqlId}") % 2;

        return (sql.DmlType, variant) switch
        {
            ("SELECT", 0) => $"select t.id, t.customer_no, t.status, t.amount, t.created_at, r.description from {s}.{o} t inner join {s}.{j} r on r.id = t.ref_id where t.customer_no = :b1 and t.created_at between :b2 and :b3 and t.status in ('A', 'P') order by t.created_at desc fetch first 50 rows only",
            ("SELECT", _) => $"select /*+ index(t {o}_ix1) */ t.branch_code, count(*) as cnt, sum(t.amount) as total_amount from {s}.{o} t where t.process_date >= trunc(sysdate) - :b1 and exists (select 1 from {s}.{j} x where x.id = t.ref_id and x.is_active = 1) group by t.branch_code having count(*) > :b2 order by total_amount desc",
            ("INSERT", 0) => $"insert into {s}.{o} (id, customer_no, ref_id, amount, status, created_at, created_by) values ({s}.{o}_seq.nextval, :b1, :b2, :b3, 'P', systimestamp, :b4)",
            ("INSERT", _) => $"insert into {s}.{o} (id, ref_id, amount, status, created_at) select {s}.{o}_seq.nextval, r.id, r.amount, 'A', sysdate from {s}.{j} r where r.process_date = trunc(sysdate) and r.status = :b1",
            ("UPDATE", 0) => $"update {s}.{o} set status = :b1, updated_at = systimestamp, updated_by = :b2 where id = :b3 and status <> :b1",
            ("UPDATE", _) => $"update {s}.{o} t set t.amount = (select sum(r.amount) from {s}.{j} r where r.ref_id = t.id), t.updated_at = sysdate where t.process_date = trunc(sysdate) - 1",
            ("DELETE", 0) => $"delete from {s}.{o} where created_at < add_months(trunc(sysdate), -:b1) and status = 'C'",
            _ => $"delete from {s}.{o} t where not exists (select 1 from {s}.{j} r where r.id = t.ref_id) and t.created_at < sysdate - :b1",
        };
    }

    private static DetectedSql GetDetectedSql(string? dbName, string? sqlId)
    {
        if (sqlId != null && DetectedSqls.TryGetValue(sqlId, out var sql))
        {
            return sql;
        }

        // Liste dışında sorgulanan SQL ID'ler için tutarlı bir yedek kayıt üretilir
        var random = new Random(StableHash($"fallback|{dbName}|{sqlId}"));
        return new DetectedSql(dbName ?? "", "PATM", "CUSTOMER", "ACCOUNT", PickDmlType(random), DateTime.Today.AddDays(-2).AddHours(9));
    }

    private static string PickDmlType(Random random) => random.Next(100) switch
    {
        < 55 => "SELECT",
        < 75 => "INSERT",
        < 93 => "UPDATE",
        _ => "DELETE"
    };

    private static string MakeSqlId(Random random)
    {
        var chars = new char[13];
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = SqlIdAlphabet[random.Next(SqlIdAlphabet.Length)];
        }
        return new string(chars);
    }

    private static string FormatBytes(long bytes) => bytes switch
    {
        >= 1024 * 1024 => $"{bytes / (1024 * 1024)}M",
        >= 1024 => $"{bytes / 1024}K",
        _ => bytes.ToString(CultureInfo.InvariantCulture)
    };
}
