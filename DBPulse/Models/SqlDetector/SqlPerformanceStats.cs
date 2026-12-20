namespace DBPulse.Models.SqlDetector;

/// <summary>Bir SQL ID'nin snapshot bazındaki performans istatistiği.</summary>
public class SqlPerformanceStats
{
    public string InstanceId { get; set; } = string.Empty;
    public string BeginTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string SchemaName { get; set; } = string.Empty;
    public string PlanHashValue { get; set; } = string.Empty;
    public string Buffer { get; set; } = string.Empty;
    public string Elapsed { get; set; } = string.Empty;
    public string RowDelta { get; set; } = string.Empty;
    public string ExecutionsDelta { get; set; } = string.Empty;
    public string SqlProfile { get; set; } = string.Empty;
}
