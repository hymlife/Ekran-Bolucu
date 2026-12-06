<div align="center">

# EkranBölücü

**Monitörünüzü, her biri ayrı bir monitör gibi davranan alanlara bölün.**

Windows 10 / 11 • Tek dosya • Kurulum yok • Türkçe arayüz

</div>

---

## Bu uygulama ne yapar?

Geniş (ultrawide) bir monitörünüz var ve ekranın tamamını tek bir pencereyle doldurmak istemiyorsunuz. Pencereleri düzenli yan yana koymak için araçlar var, ama hepsinde aynı sıkıntı yaşanıyor: **büyüt (□) tuşuna bastığınız anda pencere yine bütün ekranı kaplıyor.**

EkranBölücü bunu çözer. Ekranı alanlara bölersiniz ve **her alan gerçek bir monitör gibi davranır**:

- Bir pencerede büyüt tuşuna basınca pencere bütün monitörü değil, **bulunduğu alanı** kaplar.
- Başlığa çift tıklamak ve `Win + ↑` de aynı şekilde çalışır.
- Tekrar büyüt tuşuna basınca pencere eski boyutuna döner.

Böylece kendinize göre bir çalışma ortamı kurarsınız. Örneğin ultrawide ekranı 5 alana bölüp ortada kod editörünü, kenarlarda tarayıcı, sohbet ve terminali sabit tutarsınız. Hepsi "tam ekran" gibi davranır ama birbirini ezmez.

## Neden EkranBölücü?

| | Genel pencere yerleştirme araçları | **EkranBölücü** |
|---|---|---|
| Büyüt (□) tuşu | Yine bütün monitörü kaplar | **Bulunduğu alanı kaplar** |
| Pencereyi alana oturtma | Sürükle-bırak | Büyüt tuşu, çift tık, `Win+↑`, sürükle-bırak veya tek kısayol |
| Her zaman üstte | Genelde ayrı bir araç gerekir | **Aynı uygulamada, istediğiniz tuşa** (fare yan tuşu dahil) |
| Kurulum | Çoğu zaman yükleyici | **Tek `.exe`, kurulum yok** |
| Düzen oluşturma | Karmaşık menüler | Tıkla böl, sürükle boyutlandır, birleştir |

## Özellikler

### Alanlar sanal monitör gibi davranır
- Büyüt tuşu, başlığa çift tık ve `Win+↑` pencereyi tüm monitöre değil **alana** oturtur.
- `Shift` basılıyken büyütürseniz Windows'un normal davranışı çalışır (tüm monitör).
- Pencerenin görünmez kenarlıkları telafi edilir, alanlar arasında boşluk ya da taşma olmaz.
- Tekrar büyüt tuşuna basınca eski boyuta dönülür.

### Kolay düzen oluşturma
- **Hazır şablonlar:** Sütunlar, Satırlar, Kılavuz (2×2, 3×2…), Öncelik kılavuzu ve ultrawide için **sol 2 küçük + orta büyük + sağ 2 küçük**.
- **Kılavuz editörü:** Bir alana tıkla, yatay böl. `Shift` + tıkla, dikey böl. Ayırıcıları sürükleyerek boyutlandır. `Ctrl` ile seçip birleştir.
- **Serbest (tuval) editörü:** Dikdörtgen ekle, sürükle, köşeden boyutlandır. Alanlar üst üste gelebilir.
- Editör, monitörün üzerinde yarı saydam bir katman olarak açılır. Her alanda numarası ve **piksel boyutu** yazar.
- Düzenlere isim verin, kopyalayın, düzenleyin, silin. İsteğe bağlı alan boşluğu (px).
- Düzenler **monitöre bağlı** saklanır. Monitör çıkarılıp tekrar takılınca düzeni geri gelir.

### Sürükle-bırak yerleştirme
- Pencereyi sürüklerken `Shift` basılı tutun, alanlar belirir, üzerine gelinen alan vurgulanır, bırakınca pencere oturur.
- `Shift + Ctrl` ile **birden fazla alana yayılın**.
- Tetikleyici tuşlar ayarlardan değiştirilebilir.
- Alandan dışarı sürüklenen pencere eski boyutuna döner (ayarlanabilir).

### Her zaman üstte, istediğiniz tuşa
- **Tuş yakala** butonuna basın, sonra istediğiniz tuşa basın. Hepsi atanabilir:
  - Klavye kombinasyonları (`Ctrl` / `Alt` / `Shift` / `Win` + tuş)
  - **Fare yan tuşları** (Geri / İleri), isterseniz modifier ile birlikte
  - Orta tuş
- Aynı tuşa tekrar basınca kapanır.
- Hangi pencereye uygulanacağını seçin: **farenin altındaki** ya da **aktif** pencere.
- Yan tuşun normal işlevi (tarayıcıda geri/ileri) engellensin mi, siz seçin.
- Üstte sabit pencerenin etrafında **renkli ince çerçeve** çıkar ve pencereyi takip eder. Renk ve kalınlık ayarlanabilir.

### Diğer
- Bağlı monitörleri, Windows "Ekran ayarları"ndaki gibi gerçek konum ve oranlarıyla gösterir (çözünürlük ve ölçek dahil).
- Farklı ölçeklemeli monitörlerde doğru çalışır (Per-Monitor DPI v2).
- Sistem tepsisinde çalışır: "Alanları göster", "Windows açılışında başlat", "Çıkış".
- Hariç tutulan programlar listesi. Görev çubuğu, masaüstü, araç pencereleri ve tam ekran oyunlar etkilenmez.
- Kısayol sistemi genişletilebilir: "farenin altındaki pencereyi alana oturt", "alanları göster" gibi eylemler de atanabilir.
- Tek örnek çalışır. Tekrar açarsanız mevcut pencere öne gelir.
- PowerToys FancyZones çalışıyorsa çakışma uyarısı verir.

## Kurulum

1. [Releases](../../releases) sayfasından **`EkranBolucu.exe`** dosyasını indirin.
2. Çift tıklayıp çalıştırın. Kurulum ya da .NET yüklemeniz gerekmez.

> Uygulama imzalı olmadığı için Windows SmartScreen "Bilinmeyen yayıncı" uyarısı gösterebilir. **Ek bilgi → Yine de çalıştır** deyin.

Gereksinimler: Windows 10 veya 11 (64 bit).

## Hızlı başlangıç

1. Uygulamayı açın. Bağlı monitörleriniz gerçek konumlarıyla görünür.
2. Düzenlemek istediğiniz monitöre tıklayın.
3. Bir **şablon** seçin ya da **Yeni düzen oluştur** ile kendi düzeninizi çizin.
4. Bir pencerenin büyüt (□) tuşuna basın. Pencere bulunduğu alanı kaplar.
5. **Ayarlar → Kısayollar** bölümünden "Her zaman üstte" için **Tuş yakala**'ya basıp istediğiniz tuşa basın.

Pencereyi kapatınca uygulama sistem tepsisine iner ve arka planda çalışır. Tamamen kapatmak için tepsi simgesine sağ tıklayıp **Çıkış** deyin.

## Kısayollar ve ipuçları

| Eylem | Nasıl |
|---|---|
| Pencereyi bulunduğu alana oturt | Büyüt (□) tuşu, başlığa çift tık veya `Win + ↑` |
| Eski boyuta dön | Alandaki pencerede tekrar büyüt |
| Tüm monitörü kapla (normal büyütme) | `Shift` basılıyken büyüt |
| Sürükleyerek alana yerleştir | Pencereyi sürüklerken `Shift` basılı tut |
| Birden fazla alana yay | Sürüklerken `Shift + Ctrl` |
| Her zaman üstte aç/kapat | Sizin atadığınız tuş |
| Kılavuz editörde yatay böl | Alana tıkla |
| Kılavuz editörde dikey böl | `Shift` + tıkla |
| Editörde alanları birleştir | `Ctrl` + tıkla ile seç, sonra **Birleştir** |
| Editörde iptal | `Esc` |

## Ayarlar nerede?

`%AppData%\EkranBölücü\` klasöründe JSON olarak saklanır:

- `settings.json`: genel ayarlar, kısayollar, hangi monitörde hangi düzen
- `layouts.json`: özel düzenleriniz
- `log.txt`: tanılama günlüğü (sorun bildirirken işe yarar)

## Bilinen sınırlar

Dürüst olmak gerekirse:

- **Büyütme sırasında kısa bir titreme olur.** Windows büyütme işlemini engellemeye izin vermiyor. Pencere önce büyür, sonra alana küçülür.
- **Tarayıcıda tam ekran (YouTube vb.) alana sığmaz.** Chrome, tam ekranda pencere boyutunu kendisi belirliyor ve dışarıdan değiştirmeye izin vermiyor. Bu özellik "deneysel" olarak denendi. Tutmazsa bildirim gelir. Çözüm olarak, videoyu tarayıcı penceresine yayan bir Chrome eklentisi (ör. **Windowed**) ile birlikte kullanın. Pencere alana oturduğu için video tam o alanı kaplar.
- **Yönetici olarak çalışan pencereler** normal yetkiyle taşınamaz (Windows kısıtı). Ayarlar'dan EkranBölücü'yü yönetici olarak başlatabilirsiniz.
- `Win` tuşlu kısayollarda Windows kendi kısayollarını önce yakalayabilir.
- "Yeni açılan pencereyi son kullanıldığı alana taşı" özelliği henüz yok.
- PowerToys FancyZones ile aynı anda çalıştırmayın, çakışabilir.
- Uygulama imzasız olduğundan SmartScreen uyarısı çıkabilir.
- Testler ağırlıklı olarak 3440×1440 + 1920×1080 iki monitörlü bir sistemde yapıldı.

## Kaynaktan derleme

Gereken: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

```powershell
git clone https://github.com/hymlife/Ekran-Bolucu.git
cd Ekran-Bolucu\EkranBolucu

# Tek dosya, kurulum gerektirmeyen exe:
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -o ..\publish
```

Çıktı: `publish\EkranBolucu.exe`

### Teknik özet
C# + .NET 8 + WPF. Win32 API'leri P/Invoke ile kullanılır: `SetWinEventHook` (büyütme ve sürükleme yakalama), `WH_MOUSE_LL` / `WH_KEYBOARD_LL` (tuş yakalama, ayrı thread'de), `DwmGetWindowAttribute` (görünmez kenarlık telafisi), `EnumDisplayMonitors` (monitörler).

## Katkı

Hata bildirimleri ve öneriler için Issues bölümünü kullanabilirsiniz. Sorun bildirirken `%AppData%\EkranBölücü\log.txt` dosyasını eklemeniz işimizi kolaylaştırır.

## Lisans

[MIT](LICENSE)
