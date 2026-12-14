namespace DBPulse.Models.ObjectAnalysis;

public class DailyObjectStatsDto
{
    public string Date { get; set; } = string.Empty;
    public List<HourlyObjectStatsDto> HourlyObjectStats { get; set; } = new();
}
