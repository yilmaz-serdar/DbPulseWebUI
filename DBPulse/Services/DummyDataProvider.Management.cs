using System.Globalization;
using DBPulse.Models.Management;

namespace DBPulse.Services;

/// <summary>
/// Yönetim Paneli için izlenen veritabanları. Gerçek kaynak yerine uygulama
/// açık kaldığı sürece bellekte tutulur; ekleme/güncelleme uygulama yeniden başlatılınca sıfırlanır.
/// </summary>
public static partial class DummyDataProvider
{
    public const string StatusEnabled = "Y";
    public const string StatusDisabled = "N";

    private static readonly object MonitoredDatabasesLock = new();
    private static readonly List<MonitoredDatabase> MonitoredDatabases = CreateMonitoredDatabases();

    private static List<MonitoredDatabase> CreateMonitoredDatabases()
    {
        // Ilk üç kayıt diğer sayfalardaki database'lerle aynı ID'leri kullanır.
        var seeds = new (string Id, string Host, string Service, bool Enabled)[]
        {
            ("128", "patmdb-scan.akbank.local", "PATM_PRD", true),
            ("134", "peftdb-scan.akbank.local", "PEFT_PRD", true),
            ("345", "phvldb-scan.akbank.local", "PHVL_PRD", true),
            ("401", "pcarddb-scan.akbank.local", "PCARD_PRD", true),
            ("402", "pswiftdb-scan.akbank.local", "PSWIFT_PRD", true),
            ("403", "pcrmdb-scan.akbank.local", "PCRM_PRD", true),
            ("404", "ploandb-scan.akbank.local", "PLOAN_PRD", false),
            ("405", "pfxdb-scan.akbank.local", "PFX_PRD", true),
            ("406", "pmobdb-scan.akbank.local", "PMOB_PRD", true),
            ("407", "pinetdb-scan.akbank.local", "PINET_PRD", true),
            ("408", "paudtdb-scan.akbank.local", "PAUDIT_PRD", false),
            ("409", "pdwhdb-scan.akbank.local", "PDWH_PRD", true),
            ("410", "pposdb-scan.akbank.local", "PPOS_PRD", true),
            ("411", "pinsdb-scan.akbank.local", "PINS_PRD", true),
            ("412", "prskdb-scan.akbank.local", "PRISK_PRD", true),
            ("413", "pgldb-scan.akbank.local", "PGL_PRD", false),
            ("414", "phrdb-scan.akbank.local", "PHR_PRD", true),
            ("415", "pbatchdb-scan.akbank.local", "PBATCH_PRD", true),
            ("501", "tatmdb01.akbank.local", "TATM_TST", true),
            ("502", "teftdb01.akbank.local", "TEFT_TST", false),
            ("503", "tcarddb01.akbank.local", "TCARD_TST", true),
            ("504", "tswiftdb01.akbank.local", "TSWIFT_TST", false),
            ("505", "tcrmdb01.akbank.local", "TCRM_TST", true),
            ("601", "datmdb01.akbank.local", "DATM_DEV", true),
            ("602", "deftdb01.akbank.local", "DEFT_DEV", false),
            ("603", "dcarddb01.akbank.local", "DCARD_DEV", true),
        };

        var now = DateTime.Now;
        var list = new List<MonitoredDatabase>();
        for (var i = 0; i < seeds.Length; i++)
        {
            var seed = seeds[i];
            var analyzed = seed.Enabled
                ? now.Date.AddHours(now.Hour).AddMinutes(-20 * (i % 6) - 20).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)
                : now.Date.AddDays(-(i % 9) - 3).AddHours(2).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

            list.Add(new MonitoredDatabase
            {
                Id = seed.Id,
                HostName = seed.Host,
                Port = 1521,
                ServiceName = seed.Service,
                OcpPathU = $"secret/dbpulse/{seed.Service.ToLowerInvariant()}/username",
                OcpPathP = $"secret/dbpulse/{seed.Service.ToLowerInvariant()}/password",
                ConnectionTimeoutSec = 15,
                CommandTimeoutSec = (short)(i % 3 == 0 ? 120 : 60),
                IsEnabled = seed.Enabled ? StatusEnabled : StatusDisabled,
                // Son eklenen DEV veritabanı henüz hiç analiz edilmedi (boş tarih senaryosu)
                LastAnalyzed = i == seeds.Length - 1 ? string.Empty : analyzed,
                CreatedAt = now.Date.AddDays(-400 + i * 11)
            });
        }

        return list;
    }

    private static MonitoredDatabase Clone(MonitoredDatabase db) => new()
    {
        Id = db.Id,
        HostName = db.HostName,
        Port = db.Port,
        ServiceName = db.ServiceName,
        OcpPathU = db.OcpPathU,
        OcpPathP = db.OcpPathP,
        ConnectionTimeoutSec = db.ConnectionTimeoutSec,
        CommandTimeoutSec = db.CommandTimeoutSec,
        IsEnabled = db.IsEnabled,
        LastAnalyzed = db.LastAnalyzed,
        CreatedAt = db.CreatedAt
    };

    /// <summary>Yönetim paneli Database combo'su: Key = ID, Value = Service Name</summary>
    public static List<KeyValuePair<string, string>> GetMonitoredDatabaseOptions()
    {
        lock (MonitoredDatabasesLock)
        {
            return MonitoredDatabases
                .OrderBy(d => d.ServiceName, StringComparer.OrdinalIgnoreCase)
                .Select(d => new KeyValuePair<string, string>(d.Id, d.ServiceName))
                .ToList();
        }
    }

    /// <summary>database: ID (boş = hepsi), status: Y/N (boş = hepsi)</summary>
    public static IEnumerable<MonitoredDatabase> GetMonitoredDatabases(string? database, string? status)
    {
        lock (MonitoredDatabasesLock)
        {
            return MonitoredDatabases
                .Where(d => string.IsNullOrEmpty(database) || d.Id == database)
                .Where(d => string.IsNullOrEmpty(status) || string.Equals(d.IsEnabled, status, StringComparison.OrdinalIgnoreCase))
                .OrderBy(d => d.ServiceName, StringComparer.OrdinalIgnoreCase)
                .Select(Clone)
                .ToList();
        }
    }

    /// <summary>Hata varsa mesajını, başarılıysa null döner.</summary>
    public static string? AddMonitoredDatabase(MonitoredDatabase database)
    {
        lock (MonitoredDatabasesLock)
        {
            if (MonitoredDatabases.Any(d => string.Equals(d.ServiceName, database.ServiceName, StringComparison.OrdinalIgnoreCase)))
            {
                return $"{database.ServiceName} servis adıyla kayıtlı bir veritabanı zaten mevcut.";
            }

            var nextId = MonitoredDatabases.Select(d => int.TryParse(d.Id, out var id) ? id : 0).DefaultIfEmpty(0).Max() + 1;
            var created = Clone(database);
            created.Id = nextId.ToString(CultureInfo.InvariantCulture);
            created.LastAnalyzed = string.Empty;
            created.CreatedAt = DateTime.Now;
            MonitoredDatabases.Add(created);
            return null;
        }
    }

    /// <summary>Service Name, Id, LastAnalyzed ve CreatedAt güncellenmez. Hata varsa mesajını döner.</summary>
    public static string? UpdateMonitoredDatabase(MonitoredDatabase database)
    {
        lock (MonitoredDatabasesLock)
        {
            var existing = MonitoredDatabases.FirstOrDefault(d => d.Id == database.Id);
            if (existing == null)
            {
                return "Güncellenmek istenen veritabanı kaydı bulunamadı.";
            }

            existing.HostName = database.HostName;
            existing.Port = database.Port;
            existing.OcpPathU = database.OcpPathU;
            existing.OcpPathP = database.OcpPathP;
            existing.ConnectionTimeoutSec = database.ConnectionTimeoutSec;
            existing.CommandTimeoutSec = database.CommandTimeoutSec;
            existing.IsEnabled = database.IsEnabled;
            return null;
        }
    }
}
