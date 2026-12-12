# Duru | Windows x64

Duru, fotoğrafları bilgisayarınızda işleyen bir WPF uygulamasıdır. Real-ESRGAN ile GPU üzerinde veya fotoğraftan öğrenen uyarlamalı yöntemle CPU üzerinde çalışır.

## Derleme ve test

Windows üzerinde .NET 9 SDK ile proje dizininde çalıştırın.

    dotnet build -c Release
    dotnet bin/Release/net9.0-windows/Duru.dll --test
    dotnet run -c Release

Test sentetik görüntüyle çevrimdışı işleme, çıktı boyutları ve dosya kaydını denetler. test.log ve test-screen.png üretir. GPU testi için modelleri indirin, bir fotoğrafı 2× işleyip karşılaştırın.

## Başlangıç

1. JPG, PNG, BMP veya TIFF fotoğrafınızı pencereye bırakın.
2. Hemen denemek için Çevrimdışı seçin. Fotoğraf veya Çizim modunda ilk defa AI modellerini indir düğmesine basın. Bu işlem resmi GitHub paketini indirip %LOCALAPPDATA%\Duru\engine içine açar. Sonraki işlemler yereldir. Fotoğraf yüklenmez.
3. Önce 2× ve %70 etki deneyin. Kaliteyi artır düğmesine basın. Karşılaştırma sürgüsünün solu orijinali, sağı sonucu gösterir. Etkiyi işlemden sonra da değiştirebilirsiniz.
4. Farklı kaydet ile PNG veya JPEG seçin. Şeffaflık için PNG kullanın. JPEG saydam bölgeleri beyaza dönüştürür. Önizlemede yarı saydam kenarlar farklı görünebilir. Çıktı 8 bit/kanal olarak yazılır, orijinal EXIF ve renk profili aktarılmaz.

## Model seçimi

- Fotoğraf için Real-ESRGAN x4plus. Ayrıntıları tahmin eder. Yüzler ve küçük yazılar değişebilir. Kritik ayrıntıları orijinalden doğrulayın.
- Çizim için Real-ESRGAN x4plus anime 6B. Çizgi ve illüstrasyonlar içindir.
- Çevrimdışı için Duru'nun CPU üzerinde çalışan doğrusal regresyon modeli. Fotoğrafın küçültülmüş örneği ile orijinali arasındaki parlaklık ilişkisini öğrenir ve 2× büyütür. 4× için iki geçiş yapar. Çok küçük görüntülerde standart ölçeklemeye döner. Ağır bozulmalarda etkisi sınırlıdır.
- 1× seçimi piksel boyutunu korur. GPU motoru her zaman 4× üretir, 1× ve 2× için küçültme uygulanır. Ara görüntü sınırı 64 milyon piksel. GPU modunda girdi en çok 4 milyon piksel, çevrimdışı 1× ve 2× modunda 16 milyon pikseldir. Büyük görüntüler yüksek RAM tüketebilir.

## Elle kurulum ve kaynaklar

GPU için Vulkan destekli ekran kartı ve güncel sürücü gerekir. Otomatik indirme başarısız olursa [resmi ZIP paketini](https://github.com/xinntao/Real-ESRGAN/releases/download/v0.2.5.0/realesrgan-ncnn-vulkan-20220424-windows.zip) Duru.exe yanındaki engine klasörüne çıkarın. Motorun yanındaki models klasörünün yerini değiştirmeyin. Yalnızca güvendiğiniz paketi kullanın, uygulama buradaki çalıştırılabilir dosyayı başlatır.

Duru kaynak kodu MIT lisanslıdır. Ayrı indirilen motor ve ağırlıklar kendi lisanslarına tabidir.

- https://github.com/xinntao/Real-ESRGAN
- https://github.com/xinntao/Real-ESRGAN-ncnn-vulkan
