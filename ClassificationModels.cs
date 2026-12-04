using System;
using System.Collections.Generic;
using Microsoft.ML.Data;

namespace YMH219_ImageClassifier;

public class ImageInputData
{
    public string ImagePath { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

public class ImagePredictionRaw
{
    [ColumnName("PredictedLabel")]
    public string PredictedLabel { get; set; } = string.Empty;

    public float[] Score { get; set; } = Array.Empty<float>();
}

public class ClassProbability
{
    public string ClassName { get; set; } = string.Empty;
    public double Probability { get; set; }
}

public class PredictionResult
{
    public string FileName { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string PredictedLabel { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public List<ClassProbability> AllScores { get; set; } = new();
    public DateTime PredictedAt { get; set; } = DateTime.Now;

    public override string ToString()
    {
        return $"[{PredictedAt:HH:mm:ss}] {FileName} -> {PredictedLabel} (%{(Confidence * 100):F1})";
    }
}

public class TrainingSummary
{
    public int TotalImages { get; set; }
    public int CategoryCount { get; set; }
    public List<string> Categories { get; set; } = new();
    public double Accuracy { get; set; }
    public double DurationSeconds { get; set; }
    public string ModelPath { get; set; } = string.Empty;
}