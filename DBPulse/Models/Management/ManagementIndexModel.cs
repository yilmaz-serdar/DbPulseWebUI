namespace DBPulse.Models.Management;

public class ManagementIndexModel
{
    /// <summary>Key: database ID, Value: database (service) adı</summary>
    public List<KeyValuePair<string, string>> Databases { get; set; } = new();
    public string Database { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
