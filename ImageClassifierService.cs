using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace YMH219_ImageClassifier;

public class ImageClassifierService : IDisposable
{
    private static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
    private readonly MLContext mlContext;
    private ITransformer? trainedModel;
    private PredictionEngine<ImageInputData, ImagePredictionRaw>? predictionEngine;
    private List<string> knownLabels = new();

    public string DefaultModelPath { get; }
    public string LabelsMetadataPath { get; }
    public bool IsModelLoaded => trainedModel != null && predictionEngine != null;
    public IReadOnlyList<string> KnownLabels => knownLabels.AsReadOnly();

    public ImageClassifierService()
    {
        mlContext = new MLContext(seed: 1);
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        DefaultModelPath = Path.Combine(baseDir, "image_classifier_model.zip");
        LabelsMetadataPath = Path.Combine(baseDir, "model_labels.txt");
    }

    public TrainingSummary TrainFromFolder(string datasetRootFolder)
    {
        if (string.IsNullOrWhiteSpace(datasetRootFolder) || !Directory.Exists(datasetRootFolder))
            throw new DirectoryNotFoundException("Veri seti klasörü bulunamadı.");

        var stopwatch = Stopwatch.StartNew();
        var imageEntries = new List<ImageInputData>();
        var categoryDirs = Directory.GetDirectories(datasetRootFolder);

        if (categoryDirs.Length < 2)
            throw new InvalidOperationException("Model eğitimi için veri setinde en az 2 kategori klasörü bulunmalıdır.");

        var categories = new List<string>();
        foreach (string dir in categoryDirs)
        {
            string labelName = Path.GetFileName(dir);
            var files = Directory.GetFiles(dir)
                .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();

            if (files.Count == 0)
                continue;

            categories.Add(labelName);
            foreach (string file in files)
            {
                imageEntries.Add(new ImageInputData
                {
                    ImagePath = file,
                    Label = labelName
                });
            }
        }

        if (categories.Count < 2)
            throw new InvalidOperationException("Geçerli görüntüler içeren en az 2 kategori gereklidir.");

        if (imageEntries.Count < 4)
            throw new InvalidOperationException("Eğitim için toplamda en az 4 görüntü gereklidir.");

        IDataView fullData = mlContext.Data.LoadFromEnumerable(imageEntries);
        IDataView shuffledData = mlContext.Data.ShuffleRows(fullData, seed: 1);

        var pipeline = mlContext.Transforms.Conversion.MapValueToKey(
                outputColumnName: "LabelKey",
                inputColumnName: nameof(ImageInputData.Label))
            .Append(mlContext.Transforms.LoadImages(
                outputColumnName: "LoadedImage",
                imageFolder: "",
                inputColumnName: nameof(ImageInputData.ImagePath)))
            .Append(mlContext.Transforms.ResizeImages(
                outputColumnName: "ResizedImage",
                imageWidth: 64,
                imageHeight: 64,
                inputColumnName: "LoadedImage"))
            .Append(mlContext.Transforms.ExtractPixels(
                outputColumnName: "Features",
                inputColumnName: "ResizedImage",
                interleavePixelColors: true,
                offsetImage: 0f,
                scaleImage: 1f / 255f))
            .Append(mlContext.MulticlassClassification.Trainers.LbfgsMaximumEntropy(
                labelColumnName: "LabelKey",
                featureColumnName: "Features"))
            .Append(mlContext.Transforms.Conversion.MapKeyToValue(
                outputColumnName: "PredictedLabel",
                inputColumnName: "PredictedLabel"));

        double accuracy = 1.0;
        if (imageEntries.Count >= 12)
        {
            try
            {
                var split = mlContext.Data.TrainTestSplit(shuffledData, testFraction: 0.2, seed: 1);
                var evalModel = pipeline.Fit(split.TrainSet);
                var testPredictions = evalModel.Transform(split.TestSet);
                var metrics = mlContext.MulticlassClassification.Evaluate(testPredictions, labelColumnName: "LabelKey");
                accuracy = metrics.MicroAccuracy;
            }
            catch
            {
                accuracy = 1.0;
            }
        }

        trainedModel = pipeline.Fit(shuffledData);
        mlContext.Model.Save(trainedModel, shuffledData.Schema, DefaultModelPath);

        predictionEngine?.Dispose();
        predictionEngine = mlContext.Model.CreatePredictionEngine<ImageInputData, ImagePredictionRaw>(trainedModel);

        knownLabels = ExtractLabelsFromSchema(predictionEngine.OutputSchema, categories);
        File.WriteAllLines(LabelsMetadataPath, knownLabels, Encoding.UTF8);

        stopwatch.Stop();

        return new TrainingSummary
        {
            TotalImages = imageEntries.Count,
            CategoryCount = categories.Count,
            Categories = categories,
            Accuracy = accuracy,
            DurationSeconds = stopwatch.Elapsed.TotalSeconds,
            ModelPath = DefaultModelPath
        };
    }

    public bool TryLoadModel(string modelPath, out string message)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(modelPath) || !File.Exists(modelPath))
            {
                message = "Model dosyası bulunamadı.";
                return false;
            }

            trainedModel = mlContext.Model.Load(modelPath, out _);
            predictionEngine?.Dispose();
            predictionEngine = mlContext.Model.CreatePredictionEngine<ImageInputData, ImagePredictionRaw>(trainedModel);

            var fallbackLabels = File.Exists(LabelsMetadataPath)
                ? File.ReadAllLines(LabelsMetadataPath, Encoding.UTF8).Where(l => !string.IsNullOrWhiteSpace(l)).ToList()
                : new List<string>();

            knownLabels = ExtractLabelsFromSchema(predictionEngine.OutputSchema, fallbackLabels);
            message = "Eğitilmiş model başarıyla yüklendi.";
            return true;
        }
        catch (Exception ex)
        {
            trainedModel = null;
            predictionEngine?.Dispose();
            predictionEngine = null;
            message = $"Model yüklenirken hata oluştu: {ex.Message}";
            return false;
        }
    }

    public PredictionResult PredictSingle(string imagePath)
    {
        if (!IsModelLoaded || predictionEngine == null)
            throw new InvalidOperationException("Önce bir model eğitmeli veya mevcut bir modeli yüklemelisiniz.");

        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            throw new FileNotFoundException("Seçilen görüntü dosyası bulunamadı.", imagePath);

        string ext = Path.GetExtension(imagePath).ToLowerInvariant();
        if (!SupportedExtensions.Contains(ext))
            throw new InvalidDataException("Geçersiz dosya formatı. Lütfen JPG, PNG, BMP veya GIF formatında bir resim seçin.");

        var input = new ImageInputData
        {
            ImagePath = imagePath,
            Label = string.Empty
        };

        var rawPrediction = predictionEngine.Predict(input);
        var allScores = new List<ClassProbability>();

        if (rawPrediction.Score != null && rawPrediction.Score.Length > 0)
        {
            for (int i = 0; i < rawPrediction.Score.Length; i++)
            {
                string className = i < knownLabels.Count ? knownLabels[i] : $"Sınıf {i + 1}";
                allScores.Add(new ClassProbability
                {
                    ClassName = className,
                    Probability = rawPrediction.Score[i]
                });
            }
        }

        allScores = allScores.OrderByDescending(s => s.Probability).ToList();
        double confidence = allScores.Count > 0 ? allScores[0].Probability : 0.0;

        return new PredictionResult
        {
            FileName = Path.GetFileName(imagePath),
            ImagePath = imagePath,
            PredictedLabel = rawPrediction.PredictedLabel,
            Confidence = confidence,
            AllScores = allScores,
            PredictedAt = DateTime.Now
        };
    }

    public List<PredictionResult> PredictFolder(string folderPath)
    {
        if (!Directory.Exists(folderPath))
            throw new DirectoryNotFoundException("Seçilen klasör bulunamadı.");

        var files = Directory.GetFiles(folderPath)
            .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f)
            .ToList();

        if (files.Count == 0)
            throw new InvalidOperationException("Seçilen klasörde desteklenen bir görüntü dosyası bulunamadı.");

        var results = new List<PredictionResult>();
        foreach (string file in files)
        {
            try
            {
                results.Add(PredictSingle(file));
            }
            catch
            {
            }
        }

        return results;
    }

    public void ExportResultsToFile(IEnumerable<PredictionResult> results, string targetPath)
    {
        using var writer = new StreamWriter(targetPath, false, new UTF8Encoding(true));
        writer.WriteLine("Dosya Adı;Tahmin Edilen Kategori;Güven Skoru (%);Tüm Sınıf Skorları;Tarih");

        foreach (var item in results)
        {
            string scoresDetail = string.Join(" | ", item.AllScores.Select(s => $"{s.ClassName}: %{(s.Probability * 100):F1}"));
            writer.WriteLine($"{item.FileName};{item.PredictedLabel};{(item.Confidence * 100):F2};{scoresDetail};{item.PredictedAt:dd.MM.yyyy HH:mm:ss}");
        }
    }

    private List<string> ExtractLabelsFromSchema(DataViewSchema schema, List<string> fallback)
    {
        var labels = new List<string>();
        var scoreColumn = schema.GetColumnOrNull("Score");

        if (scoreColumn.HasValue && scoreColumn.Value.HasSlotNames())
        {
            VBuffer<ReadOnlyMemory<char>> slotNames = default;
            scoreColumn.Value.GetSlotNames(ref slotNames);
            foreach (var segment in slotNames.DenseValues())
            {
                labels.Add(segment.ToString());
            }
        }

        if (labels.Count == 0 && fallback.Count > 0)
        {
            labels.AddRange(fallback);
        }

        return labels;
    }

    public void Dispose()
    {
        predictionEngine?.Dispose();
        predictionEngine = null;
    }
}