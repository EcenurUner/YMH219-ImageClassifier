using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace YMH219_ImageClassifier;

public static class SampleDatasetGenerator
{
    private static readonly string[] Categories = { "Daire", "Kare", "Ucgen", "Yildiz" };

    public static void GenerateDataset(string datasetRoot, string testImagesRoot, int samplesPerClass = 24)
    {
        var random = new Random(42);

        if (!Directory.Exists(datasetRoot))
            Directory.CreateDirectory(datasetRoot);

        if (!Directory.Exists(testImagesRoot))
            Directory.CreateDirectory(testImagesRoot);

        foreach (string category in Categories)
        {
            string categoryFolder = Path.Combine(datasetRoot, category);
            if (!Directory.Exists(categoryFolder))
                Directory.CreateDirectory(categoryFolder);

            for (int i = 1; i <= samplesPerClass; i++)
            {
                string filePath = Path.Combine(categoryFolder, $"{category.ToLower()}_{i:D2}.png");
                DrawShapeImage(category, filePath, random);
            }

            for (int t = 1; t <= 2; t++)
            {
                string testPath = Path.Combine(testImagesRoot, $"test_{category.ToLower()}_{t}.png");
                DrawShapeImage(category, testPath, random);
            }
        }
    }

    private static void DrawShapeImage(string category, string outputPath, Random random)
    {
        int width = 128;
        int height = 128;

        using var bitmap = new Bitmap(width, height);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color bgColor = Color.FromArgb(
            random.Next(232, 252),
            random.Next(234, 252),
            random.Next(238, 255));
        g.Clear(bgColor);

        Color fillColor = category switch
        {
            "Daire" => Color.FromArgb(random.Next(20, 60), random.Next(120, 175), random.Next(200, 250)),
            "Kare" => Color.FromArgb(random.Next(200, 245), random.Next(55, 95), random.Next(55, 95)),
            "Ucgen" => Color.FromArgb(random.Next(25, 65), random.Next(160, 205), random.Next(85, 130)),
            _ => Color.FromArgb(random.Next(220, 250), random.Next(150, 195), random.Next(20, 55))
        };

        using var brush = new SolidBrush(fillColor);
        using var pen = new Pen(Color.FromArgb(40, 40, 40), 2.5f);

        int size = random.Next(66, 86);
        int x = (width - size) / 2 + random.Next(-8, 9);
        int y = (height - size) / 2 + random.Next(-8, 9);

        switch (category)
        {
            case "Daire":
                g.FillEllipse(brush, x, y, size, size);
                g.DrawEllipse(pen, x, y, size, size);
                break;

            case "Kare":
                g.FillRectangle(brush, x, y, size, size);
                g.DrawRectangle(pen, x, y, size, size);
                break;

            case "Ucgen":
                var triPoints = new PointF[]
                {
                    new PointF(x + size / 2f, y),
                    new PointF(x + size, y + size),
                    new PointF(x, y + size)
                };
                g.FillPolygon(brush, triPoints);
                g.DrawPolygon(pen, triPoints);
                break;

            case "Yildiz":
                var starPoints = CreateStarPoints(x + size / 2f, y + size / 2f, size / 2f, size / 4.5f, 5);
                g.FillPolygon(brush, starPoints);
                g.DrawPolygon(pen, starPoints);
                break;
        }

        bitmap.Save(outputPath, ImageFormat.Png);
    }

    private static PointF[] CreateStarPoints(float cx, float cy, float outerRadius, float innerRadius, int numPoints)
    {
        var points = new PointF[numPoints * 2];
        double angleStep = Math.PI / numPoints;
        double currentAngle = -Math.PI / 2;

        for (int i = 0; i < points.Length; i++)
        {
            float r = (i % 2 == 0) ? outerRadius : innerRadius;
            points[i] = new PointF(
                cx + (float)(Math.Cos(currentAngle) * r),
                cy + (float)(Math.Sin(currentAngle) * r));
            currentAngle += angleStep;
        }

        return points;
    }
}