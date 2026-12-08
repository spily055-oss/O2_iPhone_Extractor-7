namespace O2_iPhone_Extractor.Models;

public sealed class ResultItem
{
    public string Value { get; init; } = "";
    public string Display { get; set; } = "";
    public int Occurrences { get; init; } = 1;
}
