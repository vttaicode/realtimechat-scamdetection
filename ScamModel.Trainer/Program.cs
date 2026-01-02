using Microsoft.ML;
using Microsoft.ML.Data;
using ScamModel.Shared;

public class RawRow
{
    [LoadColumn(0)] public string Label { get; set; } = "";
    [LoadColumn(1)] public string Text { get; set; } = "";
}

class Program
{
    static void Main()
    {
        var ml = new MLContext(seed: 42);

        var loader = ml.Data.CreateTextLoader(new TextLoader.Options
        {
            HasHeader = true,
            Separators = new[] { ',' },
            AllowQuoting = true,
            Columns = new[]
            {
                new TextLoader.Column(nameof(RawRow.Label), DataKind.String, 0),
                new TextLoader.Column(nameof(RawRow.Text), DataKind.String, 1),
            }
        });

        var raw = loader.Load("data.csv");

        // Convert label string -> bool
        var rows = ml.Data.CreateEnumerable<RawRow>(raw, reuseRowObject: false)
            .Select(r => new ScamModelInput
            {
                Label = r.Label.Trim().Equals("spam", StringComparison.OrdinalIgnoreCase),
                Text = r.Text ?? ""
            });

        var data = ml.Data.LoadFromEnumerable(rows);
        var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);

        var textOptions = new Microsoft.ML.Transforms.Text.TextFeaturizingEstimator.Options
        {
            KeepDiacritics = true,
            KeepPunctuations = true, // rất hữu ích cho pattern scam: [.] *1234 hxxp
            WordFeatureExtractor = new Microsoft.ML.Transforms.Text.WordBagEstimator.Options
            {
                NgramLength = 2,
                UseAllLengths = true
            },
            CharFeatureExtractor = new Microsoft.ML.Transforms.Text.WordBagEstimator.Options
            {
                NgramLength = 5,
                UseAllLengths = false
            }
        };

        var pipeline =
            ml.Transforms.Text.FeaturizeText("Features", textOptions, nameof(ScamModelInput.Text))
            .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
                labelColumnName: nameof(ScamModelInput.Label),
                featureColumnName: "Features"));

        var model = pipeline.Fit(split.TrainSet);

        var preds = model.Transform(split.TestSet);
        var metrics = ml.BinaryClassification.Evaluate(preds, labelColumnName: nameof(ScamModelInput.Label));

        Console.WriteLine($"AUC: {metrics.AreaUnderRocCurve:0.###}");
        Console.WriteLine($"Accuracy: {metrics.Accuracy:0.###}");
        Console.WriteLine($"F1: {metrics.F1Score:0.###}");

        ml.Model.Save(model, split.TrainSet.Schema, "scam_model.zip");
        Console.WriteLine("Saved: scam_model.zip");
    }
}
