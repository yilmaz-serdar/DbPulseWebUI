namespace DBPulse.Models.ObjectAnalysis;

public class ObjectAnalysisViewModel
{
    public List<KeyValuePair<string, string>> Databases { get; set; } = new();
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
}
