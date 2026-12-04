# YMH219 - ML.NET ile Görüntü Sınıflandırma (Image Classifier)

Bu proje, **YMH 219 Nesne Tabanlı Programlama** dersi ek uygulama ödevi kapsamında geliştirilmiş; **Microsoft.ML (ML.NET)** ve **Microsoft.ML.ImageAnalytics** kütüphaneleri kullanılarak çok sınıflı görüntü sınıflandırma modeli eğiten, kaydeden ve seçilen tekli veya toplu görüntüler üzerinde olasılık skorlarıyla tahmin yürüten bir Windows Forms masaüstü uygulamasıdır.

---

## 🚀 Proje Amacı ve Açıklaması
Bu uygulamanın temel amacı; hazır bir makine öğrenmesi kütüphanesinin (`ML.NET`) nesne tabanlı bir C# masaüstü uygulamasına entegre edilmesini sağlamaktır. Uygulama:
- Etiketli görüntü klasörlerinden (`Dataset/KategoriAdı/`) otomatik veri yükler, görüntüleri yeniden boyutlandırır ve piksel özniteliklerini çıkararak `LbfgsMaximumEntropy` çok sınıflı sınıflandırma algoritması ile modeli eğitir.
- Eğitilen modeli `.zip` formatında diske kaydeder ve açılışta otomatik yükler.
- Kullanıcının seçtiği bir görüntüyü arayüzde (`PictureBox`) önizler, tahmin edilen kategoriyi, ana güven skorunu ve tüm sınıflara ait olasılık dağılımını listeler.
- Eksik/bozuk görüntü veya model dosyası durumlarında kapsamlı hata yönetimi uygular.

---

## 🛠️ Kullanılan Teknolojiler ve NuGet Paketleri
- **Programlama Dili:** C# 13 / .NET 10.0
- **Platform:** Windows Forms (WinForms Desktop)
- **Makine Öğrenmesi Çerçevesi:** `Microsoft.ML` (MLContext, LbfgsMaximumEntropy, TrainTestSplit, PredictionEngine)
- **Görüntü İşleme:** `Microsoft.ML.ImageAnalytics` (`LoadImages`, `ResizeImages`, `ExtractPixels`)
- **Dosya & Raporlama:** `System.IO`, `StreamWriter` (CSV dışa aktarma), `System.Drawing` (GDI+ veri üretimi)
- **Sürüm Kontrolü:** Git & GitHub

---

## 📊 Veri Seti ve Eğitim Ortamı Bilgileri
- **Veri Seti:** Uygulama içi `SampleDatasetGenerator` ile oluşturulan **4 kategorili** (`Daire`, `Kare`, `Ucgen`, `Yildiz`) görsel veri seti *(ayrıca kullanıcı kendi özel klasör veri setini de seçip eğitebilmektedir)*.
- **Veri Sayısı:** Her kategori için 24 eğitim + 2 bağımsız test görüntüsü olmak üzere toplam **96 eğitim görüntüsü** ve **8 test görüntüsü**.
- **Veri Bölme (Validation):** `%80 Eğitim / %20 Test` (`TrainTestSplit`), gerçek test doğruluğu (**%100,0 MicroAccuracy**).
- **Eğitim Ortamı:** CPU tabanlı eğitim (`64x64` piksel RGB normalize edilmiş vektörler, ortalama eğitim süresi ~6.48 saniye).

---

## 💻 Kurulum ve Çalıştırma Adımları

1. **Depoyu Klonlayın:**
   ```bash
   git clone https://github.com/EcenurUner/YMH219-ImageClassifier.git
   ```
2. **Projeyi Açın:**
   - `YMH219-ImageClassifier.sln` veya `.csproj` dosyasını **Visual Studio 2022 / 2026** ile açın.
3. **NuGet Paketlerini Geri Yükleyin:**
   - Derleme sırasında `Microsoft.ML` ve `Microsoft.ML.ImageAnalytics` paketleri otomatik olarak yüklenecektir.
4. **Çalıştırın:**
   - `F5` tuşuna basarak uygulamayı başlatın.
   - İlk kullanımda **"🧪 Örnek Veri Seti Oluştur & Eğit"** (veya kendi klasörünüz için **"📂 Veri Seti Klasörü Eğit"**) butonuna basarak modeli eğitin.
   - Ardından **"🖼️ Görüntü Seç & Tahmin Et"** veya **"📁 Klasörü Toplu Tahmin Et"** butonları ile görüntüleri sınıflandırın.

---

## ✨ Uygulamanın Temel Özellikleri ve OOP Mimarisi

Proje, nesne tabanlı programlamanın Sorumlulukların Ayrılığı (Separation of Concerns) prensibine uygun olarak 4 ana bileşenden oluşmaktadır:

- **`ClassificationModels.cs` (Veri Modelleri):** ML.NET girdi/çıktı şemalarını (`ImageInputData`, `ImagePredictionRaw`) ve UI raporlama nesnelerini (`ClassProbability`, `PredictionResult`, `TrainingSummary`) kapsüller.
- **`ImageClassifierService.cs` (ML.NET Eğitim ve Tahmin Motoru):** `LoadImages -> ResizeImages(64x64) -> ExtractPixels -> LbfgsMaximumEntropy -> MapKeyToValue` boru hattını kurar; modeli `.zip` olarak diske kaydeder/yükler, tekli ve toplu tahmin yapar ve sonuçları `.csv`/`.txt` formatında dışa aktarır.
- **`SampleDatasetGenerator.cs` (Veri Seti Üreticisi):** 4 kategoride farklı boyut, konum ve renk tonlarına sahip etiketli `.png` eğitim ve test görüntülerini üretir.
- **`Form1.cs` (Kullanıcı Arayüzü & Asenkron Olay Katmanı):** Asenkron (`Task.Run`) model eğitimi sırasında arayüzü kilitlemeden bildirim verir; görüntü önizleme (`PictureBox`), tüm sınıf olasılıkları tablosu (`ListView`) ve tahmin geçmişini (`ListBox`) yönetir.

---

## 📸 Ekran Görüntüleri

### 1. Tekli & Toplu Tahmin ve Sınıf Olasılıkları Ekranı
Seçilen test görüntüsünün önizlenmesi, tahmin edilen kategori, güven skoru, tüm sınıfların olasılık dağılımı ve toplu tahmin geçmişi:
![Tekli ve Toplu Tahmin](screenshot1.png)

### 2. Model Eğitimi ve Doğruluk Raporu
CPU üzerinde 4 kategorili (96 görüntülü) veri setinin eğitilmesi ve test doğruluğu raporu:
![Model Eğitimi ve Doğruluk](screenshot2.png)

---

## ⚠️ Bilinen Sınırlamalar / Geliştirme Notları
- Mevcut model CPU dostu ve hızlı çalışan piksel tabanlı `LbfgsMaximumEntropy` algoritmasını kullanmaktadır. Büyük boyutlu ve karmaşık doğal fotoğraflarda doğruluk oranını artırmak için gelecek sürümlerde `Microsoft.ML.Vision` (ResNet50 Transfer Learning) entegrasyonu eklenebilir.
- Kamera (Webcam) üzerinden anlık kare yakalayıp sınıflandırma özelliği eklenebilir.

---

## 👤 Öğrenci Bilgileri
- **Ad Soyad:** Ecenur Üner
- **Öğrenci No:** [250541078]
- **Ders:** Nesne Tabanlı Programlama (YMH 219)