namespace DBPulse.Models.SqlDetector;

/// <summary>
/// Execution plan sonucu. Kolon başlıkları dinamiktir: Headers tablonun kolon adlarını,
/// Data ise her satırda hangi kolonda hangi değerin gösterileceğini (kolon adı -> değer) tutar.
/// </summary>
public class ExplainPlanResult
{
    public bool HasData => Data.Count > 0;
    public List<string> Headers { get; set; } = new();
    public List<Dictionary<string, object?>> Data { get; set; } = new();
}
