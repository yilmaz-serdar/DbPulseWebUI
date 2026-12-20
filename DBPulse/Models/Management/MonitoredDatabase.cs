namespace DBPulse.Models.Management;

public class MonitoredDatabase
{
    public string Id { get; set; } = string.Empty;
    public string HostName { get; set; } = string.Empty;
    public short Port { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    /// <summary>Kullanıcı adı secret yolu (ekranda "User Secret")</summary>
    public string OcpPathU { get; set; } = string.Empty;
    /// <summary>Şifre secret yolu (ekranda "Password Secret")</summary>
    public string OcpPathP { get; set; } = string.Empty;
    public short ConnectionTimeoutSec { get; set; }
    public short CommandTimeoutSec { get; set; }
    /// <summary>"Y" = Aktif, "N" = Pasif</summary>
    public string IsEnabled { get; set; } = string.Empty;
    /// <summary>dd.MM.yyyy HH:mm biçiminde; hiç analiz edilmediyse boş</summary>
    public string LastAnalyzed { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
