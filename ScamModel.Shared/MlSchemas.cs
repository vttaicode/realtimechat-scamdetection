// using Microsoft.ML.Data;

// namespace ScamModel.Shared;

// public class ScamModelInput
// {
//     public bool Label { get; set; }         // true = spam/scam
//     public string Text { get; set; } = "";
// }

// public class ScamModelPrediction
// {
//     [ColumnName("PredictedLabel")]
//     public bool IsScam { get; set; }

//     public float Probability { get; set; }
//     public float Score { get; set; }
// }

using Microsoft.ML.Data;

namespace ScamModel.Shared;

public class ScamModelInput
{
    [LoadColumn(0)] public bool Label { get; set; }      // cột label
    [LoadColumn(1)] public string Text { get; set; } = ""; // cột text
}

public class ScamModelPrediction
{
    [ColumnName("PredictedLabel")]
    public bool IsScam { get; set; }

    public float Probability { get; set; }
    public float Score { get; set; }
}
