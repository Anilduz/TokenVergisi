# TokenVergisi

[![CI](https://github.com/Anilduz/tokenvergisi/actions/workflows/ci.yml/badge.svg)](https://github.com/Anilduz/tokenvergisi/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

**Türkçe metnin LLM tokenizer'larında ödediği "token vergisini" ölçen ve azaltmaya yardım eden .NET aracı.**
*English summary [below](#english).*

Aynı içeriği Türkçe yazdığınızda modele giden token sayısı artar. Token başına ödeme yapıldığı ve bağlam penceresi token ile ölçüldüğü için bu fark doğrudan maliyete ve sığan içerik miktarına yansır. Bu konuda makaleler ve benchmark'lar var (aşağıda [kaynaklar](#kaynaklar)). TokenVergisi ise geliştiricinin günlük işinde kullanacağı bir araç olarak tasarlandı:

- `tokenvergisi count`: kendi metninizin farklı tokenizer'lardaki token sayısı ve token parçaları
- `tokenvergisi compare`: Türkçe ve İngilizce iki metnin oranı
- `tokenvergisi bench`: paralel külliyat üzerinde Markdown/JSON/CSV rapor ve SVG grafik
- `tokenvergisi diet`: Türkçe prompt'lar için ölçülmüş "prompt diyeti" önerileri
- `TokenVergisi.Core`: aynı ölçümleri kendi kodunuzda yapmak için kütüphane
- [`docs/index.html`](docs/index.html): sonuçları gösteren statik sayfa (GitHub Pages)

![Türkçe / İngilizce token oranı](docs/ratio.svg)

## Bulgular

Depodaki 100 paralel cümle çiftiyle (`data/corpus/tr-en.tsv`: 40 yazılım, 30 yapay zekâ, 30 gündelik) ölçüldü. Tam rapor: [`docs/report.md`](docs/report.md). Sayıları kendiniz üretmek için `./scripts/bench.sh` çalıştırın.

| Tokenizer | Neye karşılık gelir | TR token | EN token | TR/EN oranı | Vergi | TR token/kelime | EN token/kelime |
|---|---|---:|---:|---:|---:|---:|---:|
| `o200k_base` | GPT-4o, GPT-4o mini, GPT-4.1, o1/o3/o4-mini | 1932 | 1367 | **1.41** | +41% | 2.27 | 1.12 |
| `mistral_tekken_v3` | Mistral NeMo / Pixtral dönemi (Tekken) | 2168 | 1382 | **1.57** | +57% | 2.55 | 1.13 |
| `cl100k_base` | GPT-4, GPT-3.5-turbo, text-embedding-3 | 2639 | 1371 | **1.92** | +92% | 3.10 | 1.12 |
| `mistral_sp_v1` | Mistral 7B v0.1 / Mixtral 8x7B v0.1 (32k SentencePiece) | 3371 | 1444 | **2.33** | +133% | 3.97 | 1.18 |
| `r50k_base` | GPT-3 / GPT-2 sözlüğü (eski referans) | 3437 | 1390 | **2.47** | +147% | 4.04 | 1.14 |

Ölçülenler:

1. **Vergi her tokenizer'da var, yeni sözlüklerde daha düşük.** o200k_base aynı içerik için İngilizcenin 1.41 katı token kullanıyor. cl100k_base'de bu oran 1.92, eski r50k_base'de 2.47.
2. **Teknik metin daha pahalı.** o200k_base'de oran gündelik cümlelerde 1.21, yazılım cümlelerinde 1.52, yapay zekâ cümlelerinde 1.48.
3. **Ekler token ekliyor.** o200k_base'de *ev → evler → evlerimiz → evlerimizden → evlerimizdekiler* sırasıyla 1 → 2 → 3 → 4 → 5 token. Ölçülen her ek zincirinde ek başına ortalama 0.75–1.0 token (cl100k_base'de 0.75–1.75).
4. **Türkçe karakterleri ASCII'ye çevirmek (ı→i, ş→s…) yeni modellerde işe yaramıyor.** o200k_base'de toplam token +5.4%, Tekken'de +3.4% artıyor. Eski sözlüklerde ise azalıyor (cl100k_base −7.6%, r50k_base −19.4%, Mistral SP −17.9%). GPT-4o sınıfı modellerde metni bozmanın bir faydası yok.
5. **Prompt diyeti (6 örnek prompt, o200k_base):**
   - Dolgu ifadelerini otomatik silmek ("lütfen", "eğer mümkünse", "şimdiden teşekkürler"…): **−8.1%**
   - Prompt'u kısa ve net Türkçeyle yeniden yazmak: **−49.9%**
   - Talimatları İngilizce, içeriği Türkçe yazmak (5 örnek): **−53.0%**. Aynı 5 örnekte kısa Türkçe sürüme göre **%8.5 daha az** (279'a karşı 305 token).
   - Tek bir örnekte terimleri tutarlı hale getirmek (token/belirteç/jeton → token): −6.7%

   Bu örneklerdeki "önce" prompt'ları bilerek uzun yazıldı. Sizin prompt'larınızda tasarruf farklı olacaktır. **Model çıktı kalitesi ölçülmedi**; yalnızca giriş token sayısı ölçüldü.

## Kurulum ve kullanım

Gereksinim: .NET 10 SDK.

```bash
git clone https://github.com/Anilduz/tokenvergisi && cd tokenvergisi
dotnet build
alias tv="dotnet run --project src/TokenVergisi.Cli --"

tv count "Yazılımcılarımızdan biri çalıştırılabilirlik testini değiştiremedi." --pieces --fold
tv compare "Bağlam penceresi dolduğunda model eski mesajları unutur." "When the context window fills up, the model forgets older messages."
tv diet -f prompt.txt
tv diet --samples
tv bench --out rapor/
tv report rapor/report.json --format csv
tv tokenizers
tv fetch-vocab        # isteğe bağlı Mistral tokenizer dosyalarını indirir
```

Ya da dotnet tool olarak:

```bash
dotnet pack src/TokenVergisi.Cli -c Release -o nupkg
dotnet tool install --global TokenVergisi --add-source ./nupkg
tokenvergisi count "Merhaba dünya"
```

Örnek çıktı (`count --pieces`, kısaltılmış):

```
tokenizer              tokens  tok/word  ascii-folded
o200k_base                 19      3.80            20
  Y|az|ılı|mc|ılar|ımız|dan| biri| çalış|tır|ıl|abilir|lik| test|ini| değişt|ire|medi|.
cl100k_base                25      5.00            24
  Y|az|ılı|mc|ı|lar|ım|ız|dan| bir|i| çalış|t|ır|ıl|abilir|lik| test|ini| de|ği|şt|ire|medi|.
```

### Kütüphane

```csharp
using TokenVergisi.Analysis;
using TokenVergisi.Diet;
using TokenVergisi.Tokenization;

var o200k = TokenizerCatalog.CreateBuiltIn("o200k_base");
var cmp = ParallelComparison.Compare(o200k, "Kod incelemesi yapıldı.", "The code was reviewed.");
Console.WriteLine($"{cmp.Ratio:0.00}x, +{cmp.TaxPercent:0}%");

var diet = PromptDiet.Analyze(myTurkishPrompt, o200k);
foreach (var s in diet.Suggestions) Console.WriteLine($"{s.Kind}: {s.Message} ({s.TokensSaved} token)");
```

## Tokenizer'lar: neyi ölçüyoruz, neyi ölçemiyoruz

| Id | Kaynak | Kesinlik |
|---|---|---|
| `o200k_base`, `cl100k_base`, `r50k_base` | [Microsoft.ML.Tokenizers](https://www.nuget.org/packages/Microsoft.ML.Tokenizers) ve `.Data.*` NuGet paketleri, çevrimdışı | Listelenen OpenAI modelleri için birebir (sohbet formatının eklediği birkaç token hariç) |
| `mistral_tekken_v3` | `tekken_240911.json`, [mistralai/mistral-common](https://github.com/mistralai/mistral-common) (Apache-2.0) | O dosyayı kullanan Mistral modelleri için birebir. Yeni Mistral modelleri farklı Tekken sürümü kullanabilir |
| `mistral_sp_v1` | `tokenizer.model.v1`, aynı depo | Mistral 7B v0.1 / Mixtral 8x7B v0.1 için birebir. Llama 2 gibi 32k SentencePiece sözlükleri için yalnızca kaba bir fikir verir |

Mistral dosyaları depoya eklenmedi. `tokenvergisi fetch-vocab` bunları GitHub'dan indirir, SHA-256 ile doğrular ve `~/.cache/tokenvergisi/vocab` (ya da `$TOKENVERGISI_VOCAB_DIR`) altına koyar. Dosyalar yoksa bu tokenizer'lar atlanır, testler ve CI onlara ihtiyaç duymaz.

**Claude ve Gemini tokenizer'ları herkese açık değil.** Bu yüzden onlar için sayı uydurmuyoruz. Bunun yerine `IProviderTokenCounter` arayüzü var. Sağlayıcının resmi SDK'sındaki token sayma çağrısını bir delegate ile bağlayıp `ProviderBenchmark.RunAsync` ile aynı külliyatı ölçebilirsiniz. Mesaj sarmalayıcısının sabit token'ları otomatik çıkarılır. Örneğin Anthropic'in [C# SDK'sı](https://www.nuget.org/packages/Anthropic) ile:

```csharp
using Anthropic;
using Anthropic.Models.Messages;
using TokenVergisi.Corpus;
using TokenVergisi.Providers;

AnthropicClient client = new(); // ANTHROPIC_API_KEY ya da `ant auth login`
var claude = new DelegateProviderTokenCounter("claude-opus-5-5", async (text, ct) =>
{
    MessageTokensCount r = await client.Messages.CountTokens(new MessageCountTokensParams
    {
        Model = "claude-opus-5-5",
        Messages = [new UserMessageParam { Content = text }],
    });
    return (int)r.InputTokens;
});
var result = await ProviderBenchmark.RunAsync(claude, ParallelCorpus.Load("data/corpus/tr-en.tsv"));
Console.WriteLine($"TR/EN: {result.Ratio:0.00}");
```

Bu örnek TokenVergisi'nin bağımlılığı değildir; testlerde gerçek API çağrılmaz, sahte bir sayaç kullanılır. Bir sağlayıcının token sayma uç noktasının ücretli ya da kotalı olup olmadığını kendi hesabınızda kontrol edin.

## Yöntem

- **Külliyat:** 100 Türkçe–İngilizce cümle çifti. Bu proje için özgün olarak yazıldı; telifli metin ya da kişisel veri içermiyor (testler e-posta, telefon ve URL olmadığını kontrol ediyor). Çeviriler doğal tutuldu, kelimesi kelimesine yapılmadı.
- **Oran:** külliyat düzeyinde `toplam TR token / toplam EN token`. Rapor ayrıca cümle bazlı medyan ve 90. yüzdelik değerini verir.
- **Kelime:** harf/rakam dizisi. Kesme işaretiyle gelen ek aynı kelimedir (`API'ye` = 1 kelime). Türkçe sondan eklemeli olduğu için aynı içerik daha az kelimeyle yazılır (külliyatta 850 TR kelimeye karşılık 1222 EN kelime). Bu yüzden "token/kelime" tek başına adil bir karşılaştırma değildir; asıl ölçü aynı içerik için TR/EN oranıdır.
- **Harf etkisi:** külliyattaki her kelime başına boşlukla (cümle içindeki gibi) ölçülür, sonra ASCII'ye çevrilmiş hali ölçülür. Fark, o harfin kelime başına getirdiği ek token'dır. "ç ğ ı ö ş ü içeren kelimeler" ile diğer kelimelerin token/kelime karşılaştırması kelime uzunluğundan da etkilenir; nedensel bir ölçüm olarak okumayın.
- **Maliyet:** `data/prices.example.json` içindeki fiyatlar **örnektir**; her satırda `lastChecked` tarihi ve `example: true` vardır. Rapor bunları "EXAMPLE" diye işaretler. Gerçek bir hesap yapmadan önce dosyayı kopyalayın, sağlayıcının fiyat sayfasından güncelleyin ve `--prices` ile verin. "Sürşarj" sütunu, İngilizcesi 1M kelime olan içeriğin Türkçe sürümü için fazladan ödenen giriş ücretidir.
- **Prompt diyeti:** `data/prompts/diet-samples.json` içindeki 6 örnek prompt ve teknik başına yeniden yazılmış sürümleri. Tasarruf, iki sürümün token sayısı karşılaştırılarak hesaplanır. `diet` komutu kendi prompt'unuzda yalnızca otomatik uygulanabilen değişikliklerin (dolgu, tekrar, boşluk) tasarrufunu ölçer. Terim ve dil önerileri ölçüm olmadan öneri olarak gösterilir.

## Sınırlamalar

- 100 cümle küçük bir örnek. Oranlar türe göre değişir; kendi metinlerinizle `bench --corpus` çalıştırın.
- Sohbet formatı (rol işaretleri, sistem prompt'u sarmalayıcısı) sayılmaz; yalnızca metin token'ları sayılır.
- Çıktı token'ları ölçülmedi. Türkçe yanıt istendiğinde çıktı tarafında da benzer bir vergi beklenir, ama bu araç bunu doğrulamıyor.
- İngilizce talimat tekniğinin model davranışını değiştirip değiştirmediği ölçülmedi. Uygulamadan önce kendi değerlendirme setinizle deneyin.
- OpenAI dışındaki modeller için eşlemeler (hangi model hangi tokenizer'ı kullanır) sağlayıcıların açıkladığı bilgilere dayanır ve zamanla değişebilir.

## Geliştirme

```bash
dotnet test                       # 59 test, ağ gerekmez
./scripts/bench.sh                # Mistral dosyalarını indirir, docs/ içindeki raporu yeniler
SKIP_FETCH=1 ./scripts/bench.sh   # dosyalar zaten varsa
dotnet list package --vulnerable --include-transitive
```

Paket sürümleri `Directory.Packages.props` içinde sabitlenmiştir.

## Kaynaklar

- *The Token Tax: Systematic Bias in Multilingual Tokenization*, arXiv:2509.05486, <https://arxiv.org/abs/2509.05486>
- *The Invisible Tax on Turkish: Why AI Costs Us More*, Towards AI, <https://pub.towardsai.net/the-invisible-tax-on-turkish-why-ai-costs-us-more-d748c2126011>
- *Lost in tokenization: Does the AI revolution treat Turkish speakers differently?*, Türkiye Today, <https://www.turkiyetoday.com/business/lost-in-tokenization-does-the-ai-revolution-treat-turkish-speakers-differently-3232277>

---

## English

**TokenVergisi** ("token tax" in Turkish) measures how many more tokens Turkish text costs than the same content in English across LLM tokenizers, and helps cut that overhead.

The token tax is already described in papers and articles (see the sources above). TokenVergisi adds the tooling around it: a .NET 10 library and `dotnet` CLI (`count`, `compare`, `bench`, `report`, `diet`, `tokenizers`, `fetch-vocab`), a 100-pair original Turkish–English corpus, a Markdown/JSON/CSV/SVG report generator, a rule-based "prompt diet" for Turkish prompts, and a static results page.

**Measured on the bundled corpus** (same content, Turkish tokens ÷ English tokens): o200k_base 1.41×, Mistral Tekken v3 1.57×, cl100k_base 1.92×, Mistral SentencePiece v1 2.33×, r50k_base 2.47×. On o200k_base, everyday sentences cost 1.21× and software sentences 1.52×. Each Turkish suffix adds roughly 0.75–1 token on o200k_base. Stripping Turkish diacritics *increases* token counts on o200k_base (+5.4%) and Tekken (+3.4%) and only helps older vocabularies. On six sample prompts (o200k_base), a concise Turkish rewrite saved 49.9%, and English instructions with Turkish content saved 53.0%. On the five samples that have both variants, English instructions used 8.5% fewer tokens than concise Turkish. Automatic filler removal alone saved 8.1%. Output quality was not measured.

**Tokenizers.** OpenAI encodings come from Microsoft.ML.Tokenizers NuGet data packages and work offline. Two Mistral tokenizers are downloaded on demand from the Apache-2.0 `mistral-common` GitHub repo and SHA-256 verified. Claude and Gemini tokenizers are not public, so the library provides an `IProviderTokenCounter` adapter for the providers' token-counting APIs. Tests never call a real API.

**Prices** in `data/prices.example.json` are dated examples, not current facts. Update them before trusting any cost figure.

Run it: `dotnet run --project src/TokenVergisi.Cli -- bench --out report/`. Tests: `dotnet test`. License: MIT.
