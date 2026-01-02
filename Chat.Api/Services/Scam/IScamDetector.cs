public record ScamAnalysisResult(bool IsScam, float Score, string Label, string[] Reasons, string ModelVersion);

public interface IScamDetector
{
    Task<ScamAnalysisResult> AnalyzeAsync(string text, CancellationToken ct = default);
}
