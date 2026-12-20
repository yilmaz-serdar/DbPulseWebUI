namespace DBPulse.Models.SqlDetector;

public class SqlDetectorIndexViewModel
{
    /// <summary>Key: database ID, Value: database adı</summary>
    public List<KeyValuePair<string, string>> Databases { get; set; } = new();
    public string Database { get; set; } = string.Empty;
    public string Schema { get; set; } = string.Empty;
    public string Object { get; set; } = string.Empty;
    public string DmlType { get; set; } = string.Empty;
    public string SqlId { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
}
