using Microsoft.Extensions.ML;
using ScamModel.Shared;

public class MlNetScamDetector : IScamDetector
{
    private readonly PredictionEnginePool<ScamModelInput, ScamModelPrediction> _pool;
    private readonly IConfiguration _config;

    public MlNetScamDetector(
        PredictionEnginePool<ScamModelInput, ScamModelPrediction> pool,
        IConfiguration config)
    {
        _pool = pool;
        _config = config;
    }

    public Task<ScamAnalysisResult> AnalyzeAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Task.FromResult(new ScamAnalysisResult(false, 0f, "Clean", Array.Empty<string>(), "mlnet"));
        }

        var input = new ScamModelInput { Text = text };
        var prediction = _pool.Predict(input);

        var threshold = _config.GetValue("Scam:Threshold", 0.85f);
        var score = prediction.Probability;
        var label = score >= threshold ? "Scam" : "Clean";
        var reasons = ScamReasonHeuristics.ExtractReasons(text);

        return Task.FromResult(new ScamAnalysisResult(label == "Scam", score, label, reasons, "mlnet"));
    }
}
