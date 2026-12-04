using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace YMH219_ImageClassifier;

public partial class Form1 : Form
{
    private readonly ImageClassifierService classifierService;
    private readonly List<PredictionResult> predictionHistory = new();

    private FlowLayoutPanel topToolbar = null!;
    private Button btnTrainSample = null!;
    private Button btnTrainCustom = null!;
    private Button btnPredictSingle = null!;
    private Button btnPredictBatch = null!;
    private Button btnExportResults = null!;

    private PictureBox picPreview = null!;
    private Label lblPredictedCategory = null!;
    private Label lblConfidenceScore = null!;
    private Label lblSelectedFile = null!;
    private ListView lvClassScores = null!;
    private ListBox lstHistory = null!;
    private Label lblStatus = null!;

    public Form1()
    {
        InitializeComponent();
        classifierService = new ImageClassifierService();
        BuildCustomUi();
        LoadInitialModelIfExists();
    }

    private void BuildCustomUi()
    {
        this.Text = "YMH219 - ML.NET ile Görüntü Sınıflandırma";
        this.Size = new Size(1100, 700);
        this.MinimumSize = new Size(920, 580);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        this.BackColor = Color.FromArgb(241, 245, 249);

        this.Controls.Clear();

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.FromArgb(15, 23, 42),
            Padding = new Padding(16, 10, 16, 10)
        };

        var lblHeader = new Label
        {
            Text = "🧠 YMH219 - ML.NET Görüntü Sınıflandırma (Image Classifier)",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        headerPanel.Controls.Add(lblHeader);

        topToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.FromArgb(30, 41, 59),
            Padding = new Padding(12, 8, 12, 8),
            WrapContents = true
        };

        btnTrainSample = CreateToolbarButton("🧪 Örnek Veri Seti Oluştur & Eğit", Color.FromArgb(16, 185, 129));
        btnTrainSample.Click += BtnTrainSample_Click;

        btnTrainCustom = CreateToolbarButton("📂 Veri Seti Klasörü Eğit", Color.FromArgb(14, 165, 233));
        btnTrainCustom.Click += BtnTrainCustom_Click;

        btnPredictSingle = CreateToolbarButton("🖼️ Görüntü Seç & Tahmin Et", Color.FromArgb(59, 130, 246));
        btnPredictSingle.Click += BtnPredictSingle_Click;

        btnPredictBatch = CreateToolbarButton("📁 Klasörü Toplu Tahmin Et", Color.FromArgb(139, 92, 246));
        btnPredictBatch.Click += BtnPredictBatch_Click;

        btnExportResults = CreateToolbarButton("💾 Sonuçları Kaydet (.csv)", Color.FromArgb(245, 158, 11));
        btnExportResults.Click += BtnExportResults_Click;

        topToolbar.Controls.Add(btnTrainSample);
        topToolbar.Controls.Add(btnTrainCustom);
        topToolbar.Controls.Add(btnPredictSingle);
        topToolbar.Controls.Add(btnPredictBatch);
        topToolbar.Controls.Add(btnExportResults);

        var statusPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            BackColor = Color.FromArgb(226, 232, 240),
            Padding = new Padding(14, 6, 14, 6)
        };

        lblStatus = new Label
        {
            Text = "Durum: Başlatılıyor...",
            ForeColor = Color.FromArgb(30, 41, 59),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        statusPanel.Controls.Add(lblStatus);

        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 480,
            SplitterWidth = 8,
            BackColor = Color.FromArgb(203, 213, 225)
        };

        var leftPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(16)
        };

        var lblPreviewTitle = new Label
        {
            Text = "Seçilen Görüntü Önizlemesi",
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59),
            Dock = DockStyle.Top,
            Height = 28
        };

        lblSelectedFile = new Label
        {
            Text = "Henüz bir görüntü seçilmedi.",
            ForeColor = Color.FromArgb(100, 116, 139),
            Dock = DockStyle.Bottom,
            Height = 28,
            TextAlign = ContentAlignment.MiddleCenter
        };

        picPreview = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(15, 23, 42),
            BorderStyle = BorderStyle.FixedSingle
        };

        leftPanel.Controls.Add(picPreview);
        leftPanel.Controls.Add(lblSelectedFile);
        leftPanel.Controls.Add(lblPreviewTitle);
        splitContainer.Panel1.Controls.Add(leftPanel);

        var rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(16)
        };

        var predictionCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 115,
            BackColor = Color.FromArgb(239, 246, 255),
            Padding = new Padding(14),
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblCardCaption = new Label
        {
            Text = "TAHMİN EDİLEN KATEGORİ VE GÜVEN SKORU",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(37, 99, 235),
            Dock = DockStyle.Top,
            Height = 20
        };

        lblPredictedCategory = new Label
        {
            Text = "Kategori: -",
            Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            Dock = DockStyle.Top,
            Height = 40
        };

        lblConfidenceScore = new Label
        {
            Text = "Güven Skoru: %0.0",
            Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(5, 150, 105),
            Dock = DockStyle.Top,
            Height = 28
        };

        predictionCard.Controls.Add(lblConfidenceScore);
        predictionCard.Controls.Add(lblPredictedCategory);
        predictionCard.Controls.Add(lblCardCaption);

        var scoresSectionPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 185,
            Padding = new Padding(0, 12, 0, 0)
        };

        var lblScoresTitle = new Label
        {
            Text = "Tüm Sınıfların Güven Skorları (Olasılık Dağılımı)",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59),
            Dock = DockStyle.Top,
            Height = 26
        };

        lvClassScores = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            Font = new Font("Segoe UI", 9.5f)
        };
        lvClassScores.Columns.Add("Kategori / Sınıf", 240);
        lvClassScores.Columns.Add("Olasılık / Güven (%)", 180);

        scoresSectionPanel.Controls.Add(lvClassScores);
        scoresSectionPanel.Controls.Add(lblScoresTitle);

        var historySectionPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 12, 0, 0)
        };

        var lblHistoryTitle = new Label
        {
            Text = "Tahmin Geçmişi ve Toplu Sonuçlar (Önizlemek İçin Tıklayın)",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59),
            Dock = DockStyle.Top,
            Height = 26
        };

        lstHistory = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5f),
            IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle
        };
        lstHistory.SelectedIndexChanged += LstHistory_SelectedIndexChanged;

        historySectionPanel.Controls.Add(lstHistory);
        historySectionPanel.Controls.Add(lblHistoryTitle);

        rightPanel.Controls.Add(historySectionPanel);
        rightPanel.Controls.Add(scoresSectionPanel);
        rightPanel.Controls.Add(predictionCard);
        splitContainer.Panel2.Controls.Add(rightPanel);

        this.Controls.Add(splitContainer);
        this.Controls.Add(statusPanel);
        this.Controls.Add(topToolbar);
        this.Controls.Add(headerPanel);
    }

    private Button CreateToolbarButton(string text, Color backColor)
    {
        var button = new Button
        {
            Text = text,
            BackColor = backColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            AutoSize = true,
            MinimumSize = new Size(140, 36),
            Padding = new Padding(10, 4, 10, 4),
            Margin = new Padding(0, 0, 8, 4),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private void LoadInitialModelIfExists()
    {
        if (classifierService.TryLoadModel(classifierService.DefaultModelPath, out string message))
        {
            string labelsInfo = classifierService.KnownLabels.Count > 0
                ? string.Join(", ", classifierService.KnownLabels)
                : "Hazır";
            lblStatus.Text = $"Model Yüklendi (CPU) | Kategoriler: {labelsInfo}";
        }
        else
        {
            lblStatus.Text = "Model henüz eğitilmedi. Başlamak için 'Örnek Veri Seti Oluştur & Eğit' butonuna basın.";
        }
    }

    private void SetBusyState(bool isBusy, string statusText)
    {
        btnTrainSample.Enabled = !isBusy;
        btnTrainCustom.Enabled = !isBusy;
        btnPredictSingle.Enabled = !isBusy;
        btnPredictBatch.Enabled = !isBusy;
        btnExportResults.Enabled = !isBusy;
        lblStatus.Text = statusText;
        Cursor = isBusy ? Cursors.WaitCursor : Cursors.Default;
    }

    private async void BtnTrainSample_Click(object? sender, EventArgs e)
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string datasetFolder = Path.Combine(baseDir, "Dataset");
        string testFolder = Path.Combine(baseDir, "TestImages");

        SetBusyState(true, "Örnek veri seti (4 kategori, 96 görüntü) oluşturuluyor ve ML.NET modeli CPU üzerinde eğitiliyor...");

        try
        {
            TrainingSummary summary = await Task.Run(() =>
            {
                SampleDatasetGenerator.GenerateDataset(datasetFolder, testFolder, 24);
                return classifierService.TrainFromFolder(datasetFolder);
            });

            string cats = string.Join(", ", summary.Categories);
            lblStatus.Text = $"Eğitim Tamamlandı (CPU) | {summary.CategoryCount} Kategori ({cats}) | Doğruluk: %{(summary.Accuracy * 100):F1} | Süre: {summary.DurationSeconds:F2} sn";

            MessageBox.Show(
                $"Örnek veri seti oluşturuldu ve ML.NET modeli başarıyla eğitildi!\n\n" +
                $"Kategoriler ({summary.CategoryCount}): {cats}\n" +
                $"Toplam Eğitim Görüntüsü: {summary.TotalImages}\n" +
                $"Test Doğruluğu (Accuracy): %{(summary.Accuracy * 100):F1}\n" +
                $"Eğitim Süresi: {summary.DurationSeconds:F2} saniye\n\n" +
                $"Şimdi 'Görüntü Seç & Tahmin Et' ile '{testFolder}' klasöründeki test resimlerini deneyebilirsiniz!",
                "Eğitim Başarılı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Eğitim sırasında hata oluştu.";
            MessageBox.Show($"Model eğitilirken hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusyState(false, lblStatus.Text);
        }
    }

    private async void BtnTrainCustom_Click(object? sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "İçinde kategori alt klasörleri (ör. Kedi, Köpek) bulunan ana veri seti klasörünü seçin."
        };

        if (fbd.ShowDialog() != DialogResult.OK)
            return;

        string selectedFolder = fbd.SelectedPath;
        SetBusyState(true, $"'{Path.GetFileName(selectedFolder)}' klasöründeki verilerle model CPU üzerinde eğitiliyor...");

        try
        {
            TrainingSummary summary = await Task.Run(() => classifierService.TrainFromFolder(selectedFolder));
            string cats = string.Join(", ", summary.Categories);
            lblStatus.Text = $"Özel Model Eğitildi (CPU) | {summary.CategoryCount} Kategori ({cats}) | Doğruluk: %{(summary.Accuracy * 100):F1}";

            MessageBox.Show(
                $"Model başarıyla eğitildi!\n\n" +
                $"Kategoriler: {cats}\n" +
                $"Toplam Görüntü: {summary.TotalImages}\n" +
                $"Test Doğruluğu: %{(summary.Accuracy * 100):F1}\n" +
                $"Süre: {summary.DurationSeconds:F2} saniye",
                "Eğitim Tamamlandı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Eğitim başarısız.";
            MessageBox.Show($"Hata: {ex.Message}", "Veri Seti / Eğitim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusyState(false, lblStatus.Text);
        }
    }

    private void BtnPredictSingle_Click(object? sender, EventArgs e)
    {
        if (!classifierService.IsModelLoaded)
        {
            MessageBox.Show("Henüz eğitilmiş veya yüklenmiş bir model yok. Lütfen önce modeli eğitin.", "Model Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string defaultTestDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestImages");
        using var ofd = new OpenFileDialog
        {
            Title = "Sınıflandırılacak Görüntüyü Seçin",
            Filter = "Görüntü Dosyaları (*.jpg;*.jpeg;*.png;*.bmp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Tüm Dosyalar (*.*)|*.*",
            InitialDirectory = Directory.Exists(defaultTestDir) ? defaultTestDir : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        };

        if (ofd.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            PredictionResult result = classifierService.PredictSingle(ofd.FileName);
            DisplayPredictionResult(result);

            predictionHistory.Insert(0, result);
            lstHistory.Items.Insert(0, result);
            lstHistory.SelectedIndex = 0;

            lblStatus.Text = $"Tahmin Tamamlandı: {result.FileName} -> {result.PredictedLabel} (%{(result.Confidence * 100):F1})";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Görüntü tahmin edilirken hata oluştu:\n{ex.Message}", "Tahmin Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnPredictBatch_Click(object? sender, EventArgs e)
    {
        if (!classifierService.IsModelLoaded)
        {
            MessageBox.Show("Henüz eğitilmiş veya yüklenmiş bir model yok. Lütfen önce modeli eğitin.", "Model Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string defaultTestDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestImages");
        using var fbd = new FolderBrowserDialog
        {
            Description = "Toplu tahmin yapılacak görüntülerin bulunduğu klasörü seçin.",
            SelectedPath = Directory.Exists(defaultTestDir) ? defaultTestDir : string.Empty
        };

        if (fbd.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            List<PredictionResult> batchResults = classifierService.PredictFolder(fbd.SelectedPath);

            if (batchResults.Count == 0)
            {
                MessageBox.Show("Seçilen klasörde tahmin edilebilecek geçerli bir görüntü bulunamadı.", "Sonuç Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            foreach (var item in batchResults.AsEnumerable().Reverse())
            {
                predictionHistory.Insert(0, item);
                lstHistory.Items.Insert(0, item);
            }

            lstHistory.SelectedIndex = 0;
            DisplayPredictionResult(batchResults[0]);
            lblStatus.Text = $"Toplu Tahmin Tamamlandı: {batchResults.Count} adet görüntü sınıflandırıldı.";

            MessageBox.Show($"{batchResults.Count} adet görüntü başarıyla sınıflandırıldı ve geçmiş listesine eklendi.", "Toplu Tahmin Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Toplu tahmin sırasında hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnExportResults_Click(object? sender, EventArgs e)
    {
        if (predictionHistory.Count == 0)
        {
            MessageBox.Show("Kaydedilecek henüz bir tahmin sonucu yok.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Title = "Tahmin Sonuçlarını Dosyaya Kaydet",
            Filter = "CSV Dosyası (*.csv)|*.csv|Metin Dosyası (*.txt)|*.txt",
            FileName = $"tahmin_sonuclari_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (sfd.ShowDialog() == DialogResult.OK)
        {
            try
            {
                classifierService.ExportResultsToFile(predictionHistory, sfd.FileName);
                lblStatus.Text = $"Sonuçlar kaydedildi: {Path.GetFileName(sfd.FileName)}";
                MessageBox.Show("Tahmin sonuçları başarıyla dosyaya kaydedildi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dosya kaydedilirken hata oluştu:\n{ex.Message}", "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void LstHistory_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lstHistory.SelectedItem is PredictionResult selected)
        {
            DisplayPredictionResult(selected);
        }
    }

    private void DisplayPredictionResult(PredictionResult result)
    {
        try
        {
            if (File.Exists(result.ImagePath))
            {
                using var fs = new FileStream(result.ImagePath, FileMode.Open, FileAccess.Read);
                using var img = Image.FromStream(fs);
                var oldImage = picPreview.Image;
                picPreview.Image = new Bitmap(img);
                oldImage?.Dispose();
            }
        }
        catch
        {
            throw new InvalidDataException("Görüntü dosyası bozuk veya geçersiz bir resim formatında.");
        }

        lblSelectedFile.Text = $"Dosya: {result.FileName}";
        lblPredictedCategory.Text = $"Kategori: {result.PredictedLabel}";
        lblConfidenceScore.Text = $"Güven Skoru: %{(result.Confidence * 100):F1}";

        lvClassScores.BeginUpdate();
        lvClassScores.Items.Clear();
        foreach (var score in result.AllScores)
        {
            var item = new ListViewItem(score.ClassName);
            item.SubItems.Add($"%{(score.Probability * 100):F2}");
            lvClassScores.Items.Add(item);
        }
        lvClassScores.EndUpdate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        picPreview.Image?.Dispose();
        classifierService.Dispose();
        base.OnFormClosed(e);
    }
}