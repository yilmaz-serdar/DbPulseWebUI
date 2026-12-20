namespace DBPulse.Models.SqlDetector;

/// <summary>Seçilen tarih aralığında ilk defa çalışmış olarak tespit edilen sorgu.</summary>
public class DatabaseObject
{
    public string Id { get; set; } = string.Empty;
    public string SchemaId { get; set; } = string.Empty;
    public string SqlId { get; set; } = string.Empty;
    public string ObjectName { get; set; } = string.Empty;
    public string DmlType { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
}
