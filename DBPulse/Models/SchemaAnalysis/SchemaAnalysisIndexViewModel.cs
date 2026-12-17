namespace DBPulse.Models.SchemaAnalysis;

public class SchemaAnalysisIndexViewModel
{
    /// <summary>Key: database ID, Value: database adı</summary>
    public List<KeyValuePair<string, string>> Databases { get; set; } = new();
    public string Database { get; set; } = string.Empty;
    public string Schema { get; set; } = string.Empty;
    public string DmlType { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
}
