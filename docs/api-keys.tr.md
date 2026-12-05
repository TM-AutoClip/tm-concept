# API anahtarı alma

[English](api-keys.md) · **Türkçe**

TM Concept online modelleri **kendi anahtarlarınla** kullanır. Ücreti sağlayıcıya doğrudan ödersin. Anahtarlar yalnız bilgisayarındaki
şifreli veritabanında durur, yalnız kendi sağlayıcısına gönderilir ve günlüğe yazılmaz. Yedeğe yalnız Ayarlar → Yedek altında
*API anahtarları*'nı işaretlersen girer (yedek dosyası yedek parolanla şifrelidir).

TM Concept'te: Ayarlar → **Anahtarlar** → sağlayıcıyı seç → anahtarı yapıştır → **Kaydet ve bağlantıyı dene**. Deneme ücretsiz bir
istektir (model ya da anahtar listesi). Bir sağlayıcıya birden çok anahtar eklenebilir (ör. "kişisel" ve "iş"). Anahtarı sayfa
istediğinde de ekleyebilirsin: anahtarı olmayan bir sağlayıcının modeliyle Üret'e ya da Kuyruğu üret'e basınca bir pencere açılır;
anahtar denenir ve yalnız çalışırsa saklanır.

API kullanımı sohbet aboneliklerinden (Claude Pro, ChatGPT Plus…) ayrı ücretlenir: abonelik API kredisi içermez.

## Anthropic (Claude)

1. **platform.claude.com**'u aç, hesap oluştur ya da giriş yap.
2. **Billing** → ödeme yöntemi ekle ve kredi al (başlamak için 5–10 $ gibi küçük bir tutar yeter).
3. **Settings → API keys → Create key**; bir ad ver (ör. "tm-concept").
4. Anahtarı hemen kopyala (bir kez gösterilir) ve TM Concept'e yapıştır.
5. Önerilen modeller: Claude Sonnet 5.5 (konsept ve video kodu), Claude Haiku 5.5 (ucuz adımlar). Veri: API verisi 30 gün tutulur,
   eğitimde kullanılmaz (sağlayıcı şartları).

## OpenAI

1. **platform.openai.com**'u aç ve giriş yap.
2. **Billing** → ödeme yöntemi ve kredi ekle.
3. **API keys → Create new secret key**.
4. Anahtarı kopyala ve TM Concept'e yapıştır.
5. Kullanıldığı yerler: sohbet modelleri, online seslendirme (gpt-4o-mini-tts), görseller, anlamsal tekrar denetimi için gömme.

## OpenRouter

**Kolay yol (0.1.97): OpenRouter ile bağlan.** Ayarlar → API anahtarları → OpenRouter → **OpenRouter ile bağlan**. Tarayıcıda OpenRouter'ın
sayfası açılır; orada izin verince TM Concept kendi hesabının bir anahtarını alır (OAuth PKCE; cevap yalnız bu bilgisayarın loopback
adresine döner, tek kullanımlık state ile denetlenir). Anahtar "OpenRouter (bağlantı)" satırı olarak kaydedilir. Tarayıcı programa
dönemezse vardığı adresi (ya da yalnız kodu) adresin altındaki kutuya yapıştır. İptal beklemeyi durdurur; 10 dakika sonra kendiliğinden
biter. **Bağlantıyı kaldır** anahtarı bu bilgisayardan kalıcı siler; iptal etmek için openrouter.ai → Settings → Keys'ten sil ("Anahtar
sayfasını aç"). Ücretsiz (`:free`) modeller için openrouter.ai → Settings → Privacy'de girdileri eğitimde kullanabilen ücretsiz uçlara
izin verilmelidir. Kod, doğrulayıcı ve anahtar hiçbir zaman günlüğe yazılmaz.

Elle:

1. **openrouter.ai**'yi aç ve giriş yap.
2. **Credits** → kredi al (alırken küçük bir ücret eklenir).
3. **Settings → Keys → Create key**.
4. Anahtarı kopyala ve TM Concept'e yapıştır.
5. Tek anahtarla birçok model ailesi. OpenRouter her çağrının kesin ücretini bildirir; TM Concept o değeri gösterir.

## Z.ai (GLM)

1. **z.ai**'yi aç ve giriş yap.
2. API hesabına bakiye ekle.
3. **API Keys** → anahtar oluştur.
4. Anahtarı kopyala ve TM Concept'e yapıştır.
5. Konsept ve görsel istemi için ucuz GLM modelleri; görsel için GLM-Image.

## Mistral

1. **console.mistral.ai**'yi aç ve giriş yap.
2. Bir plan seç ve ödeme yöntemi ekle.
3. **API Keys → Create new key**.
4. Anahtarı kopyala ve TM Concept'e yapıştır.

## DeepSeek

1. **platform.deepseek.com**'u aç ve giriş yap.
2. Bakiye yükle.
3. **API keys → Create API key**.
4. Anahtarı kopyala ve TM Concept'e yapıştır.
5. Not: şartlarda API verisinin eğitimde kullanılıp kullanılmadığı yazmıyor.

## NVIDIA API (build.nvidia.com)

1. **build.nvidia.com**'u aç ve NVIDIA hesabınla gir (ücretsiz).
2. Profil → **API Keys → Generate API Key**.
3. Anahtarı kopyala (`nvapi-` ile başlar) ve TM Concept'e yapıştır.
4. Kaydedince program anahtarının çağırabildiği modelleri okur (`GET /v1/models`); anahtar sayfasındaki **Modelleri yenile** yeniden okur.
   Programın tanıdığı modeller bilgileriyle (bağlam, yanıt sınırı, görsel okuma) gelir; diğerleri düz sohbet modeli olarak sunulur.
5. Ücretsiz bir denemedir: dakikada 40 istek ("NVIDIA deneme sınırı"), yalnız deneme ve kişisel değerlendirme için (üretimde
   kullanılmaz), girdiler modelleri geliştirmede kullanılabilir, modeller haber verilmeden kalkabilir. Bu şartlar ilk kullanımdan önce
   bir kez sorulur; program bu modellere kişi ya da yüz fotoğrafı hiç göndermez.

## fal (görseller)

1. **fal.ai**'yi aç ve giriş yap.
2. **Billing** → kredi ekle.
3. **Dashboard → Keys → Add key**.
4. Anahtarı kopyala ve TM Concept'e yapıştır.
5. fal'da ücretsiz deneme isteği yok: anahtar denenmeden kaydedilir, ilk görselde denetlenir. Fiyat görsel başınadır (FLUX 2 Flash ≈ 0,01 $).

## Google Cloud (Chirp 3 HD sesleri)

İki yol var; Ayarlar → Anahtarlar → Google Cloud'da birini seç. İkisi de varsa Google ile giriş kullanılır.

**Google ile giriş (önerilen)** — kendi projendeki bir OAuth istemcisiyle (programın ortak istemcisi yok):

1. Google Cloud Console'da bir proje aç (console.cloud.google.com/projectcreate) ya da birini seç, **proje kimliğini** (ID) not et.
2. Projeye bir faturalandırma hesabı bağla (Chirp 3 HD ücretli).
3. Projede **Cloud Text-to-Speech API**'yi etkinleştir (APIs & Services → Library).
4. **Google Auth Platform → Get started:** uygulama adı ve e-postan; kullanıcı türü **Harici** (External).
5. **Hedef kitle (Audience) → Test kullanıcıları:** kendi Google e-postanı ekle.
6. **İstemciler (Clients) → İstemci oluştur:** uygulama türü **Masaüstü uygulaması** (Desktop app); JSON dosyasını indir.
7. TM Concept'te: **İstemci dosyasını seç** (o JSON) ve proje kimliğini yaz, sonra **Google ile giriş**. Tarayıcı açılır; hesabını seçip
   izin ver ("Google bu uygulamayı doğrulamadı" uyarısı kendi uygulaman için bir kez çıkar: Devam'ı seç). Program jetonu 127.0.0.1
   üzerindeki tek seferlik bir adresle kendisi alır; tarayıcı açılmazsa gösterilen adresi kopyalayıp tarayıcına yapıştır.

İstemcin **Test** durumundayken Google girişi 7 günde düşer ve yeniden giriş gerekir; Hedef kitle sayfasında **Üretimde** (In
production) durumuna almak bunu önler. Yenileme jetonu ve istemci şifreli veritabanında anahtarlarla aynı yerde durur, yedeğe yalnız
*API anahtarları* işaretliyse girer. **Çıkış yap** onları burada siler ve girişi Google'da iptal eder. "Web uygulaması" istemcisinin
dosyası reddedilir: istemci "Masaüstü uygulaması" türünde olmalı.

**API anahtarı** — Credentials → Create credentials → API key, yalnız Text-to-Speech API ile sınırlı; yapıştırıp dene. Google'ın
belgeleri bu API için yalnız OAuth gösteriyor; anahtar reddedilirse Google ile girişi kullan.

## ElevenLabs (sesler ve müzik)

1. **elevenlabs.io**'yu açıp gir; bir plan seç (API kullanımı karakter başına ücretli).
2. **Settings → API Keys → Create API key**; TM Concept'e yapıştırıp dene (ücretsiz ses listesi isteği).
3. Anahtar kaydedilince hesabındaki sesler (hazır, klon ve My Voices'a eklenen kütüphane sesleri) arkada okunur ve sabit seslerin
   ardından sunulur. ElevenLabs'in video dilini konuşmadığını söylediği ses listelenmez; dili belli olmayan ses (genelde klon)
   listelenir, çünkü sunulan modeller çok dilli. Ses seçicideki **↻ Sesleri yenile** hesabı yeniden okur. Okunamazsa sabit sesler
   kalır, işlem paneli sebebini söyler.

## Tavily (araştırma, isteğe bağlı)

1. **tavily.com**'u aç ve ücretsiz bir hesap aç (her ay ücretsiz kullanım hakkı var; bunun için kart gerekmez).
2. Panelden API anahtarını kopyala.
3. **Ayarlar → Araştırma**'ya yapıştır (Anahtarlar'a değil) ve **Anahtarı kaydet**'e bas.
4. Yalnızca Konseptler sayfasındaki "Araştırmadan" kullanır; yalnızca Tavily'nin kendi adresine gönderilir ve günlüğe asla yazılmaz.
   Denenmeden kaydedilir: bir deneme kullanım hakkını harcardı. Bulunan sayfaları uygulama kendisi alır, sitenin robots.txt'si izin veriyorsa.

## Özel sunucu (OpenAI uyumlu)

OpenAI API'siyle konuşan her sunucu her metin adımında kullanılabilir: konu önerileri, konseptler, bir konseptin yapay zekâ
düzenlemeleri, video kodu ve görsel istemleri. Sunucu kendi bilgisayarında, ağındaki başka
bir bilgisayarda ya da internette (kendi sunucun ya da OpenAI uyumlu adres veren bir hizmet) olabilir. API anahtarı isteğe bağlıdır:
yalnız sunucu istiyorsa yaz. Program bu modellere ücret yazmaz; uzak bir hizmet ücret alıyorsa harcamayı o hizmetin panelinden izle.

1. Sunucuyu başlat ve bir model yükle. Sık kullanılan varsayılan adresler:

   | Sunucu | Adres |
   |---|---|
   | Lemonade Server (AMD; llama.cpp'yi ROCm ya da Vulkan ile çalıştırır) | `http://localhost:13305/api/v1` (eski sürümler: 8000 portu) |
   | Ollama | `http://localhost:11434` (kendiliğinden bulunur, aşağıya bak) |
   | LM Studio | `http://localhost:1234` (kendiliğinden bulunur, aşağıya bak) |
   | llama.cpp `llama-server` | `http://localhost:8080/v1` (yeni sürümler: 9931 portu) |
   | vLLM | `http://localhost:8000/v1` |
   | Ağındaki başka bir bilgisayar | `http://192.168.1.20:8080/v1` |
   | Uzak sunucu ya da hizmet | `https://sunucun.ornek.com/v1` + API anahtarı |

   AMD ekran kartları: Lemonade Server ya da llama.cpp'nin ROCm veya Vulkan sürümleri modelleri bu kartlarda çalıştırır (NVIDIA kart
   gerekmez).
2. Ayarlar → **Anahtarlar** → **Özel sunucu (OpenAI uyumlu)**'yu seç → bir ad ve adresi yaz (`/v1` ya da `/api/v1`'e kadar, http ya da
   https); API anahtarını yalnız sunucu isterse yaz.
3. **Bağlan ve modelleri listele** sunucudan modellerini ister. Kullanacaklarını işaretle (ya da model kimliğini yaz). Her biri için
   **Bağlam**'a (sunucunun modeli çalıştırdığı bağlam boyutu, llama-server'da `-c`; sunucu söylüyorsa oradan okunur) ve **En uzun
   yanıt**'a (daha fazlasını isteyen adım bunu alır) bak. Video kodu yanıtı on binlerce token tutar, bu yüzden modele geniş bir bağlam
   ver: En uzun yanıt, bağlamdan istem payı düşülerek başlar ve hiçbir çağrı isteminin yanında bağlamda kalandan fazlasını istemez. Görsel okuyan model için **Görsel okur**'u, **JSON şeması**'nı ise yalnız sunucu
   `response_format: json_schema` kabul ediyorsa işaretle (LM Studio, vLLM, yeni llama.cpp); yoksa JSON kipi istenir, ikisini de
   reddeden sunucuya istek onsuz gönderilir.
4. **Özel sunucuyu kaydet**. Modelleri artık model listelerinde "model · ad · özel sunucu, ücret yazılmaz" olarak görünür.
   Kayıtlı sunucudaki **Düzenle** onu yerinde değiştirir (modellerini kullanan adımlar onları korur). Adrese kullanıcı adı ya da parola
   yazma; gizli bilginin yeri API anahtarı alanı.

Model yüklendikten sonraki ilk istek dakikalar sürebilir: TM Concept ilk cevabı bir saate kadar bekler ve sunucu 503 (model yükleniyor)
dedikçe birkaç kez yeniden dener. Modelin düşünmesi (`reasoning_content`, `<think>…</think>`) "düşünüyor" olarak gösterilir, cevap
sayılmaz. Küçük yerel modeller büyük çevrim içi modellerden daha zayıf video kodu yazar; önce konu önerileri ve konseptlerle dene.

Sunucu listesi ayarlarla birlikte yedeğe girer; sunucunun jetonu yalnız *API anahtarları*'nı işaretlersen. Bir sunucuyu silmek, onu
kullanan adımları sen başka bir model seçene kadar modelsiz bırakır.

### Ollama ve LM Studio

Ayarlar → **Anahtarlar** açılınca TM Concept bu bilgisayarda Ollama'yı (`http://127.0.0.1:11434`) ve LM Studio'yu
(`http://127.0.0.1:1234`) arar. Çalışan biri **Bu bilgisayarda bulunanlar** altında metin modeli sayısıyla görünür; **Ekle** formu
doldurur ve modelleri listeler. Başka bir adres de olur: adresi yaz (`/v1` ile ya da onsuz) ve **Bağlan ve modelleri listele**'ye bas;
program Ollama'yı ve LM Studio'yu kendi API'lerinden tanır ve onları kendi adresleriyle saklar. LM Studio için önce sunucusunu başlat
(*Developer* sekmesi ya da `lms server start`). TM Concept bunlara model indirmez; önce orada bir model indir (`ollama pull qwen3:8b` ya
da LM Studio'nun model aramasından).

Düz bir OpenAI uyumlu sunucuya göre değişenler:

- **Liste** yalnız metin modellerini gösterir (gömme ve bulut modelleri dışarıda kalır); her birinin diskteki boyutu, görsel okuyup
  okumadığı ve düşünebilip düşünemediği yazar. Önerilen **Bağlam**, modelin eğitildiği bağlamdır ama en fazla 16 384 token: program
  modeli bu bağlamla yükler, bağlam büyüdükçe daha çok ekran kartı belleği ister. Kartında yer varsa uzun video kodu yanıtları için
  büyüt.
- **Ollama** kendi `/api/chat`'iyle çalışır: bağlam her istekle gönderilir (Ollama'nın 24 GB altı kartlardaki kendi varsayılanı
  4 096 token ve uzun istemleri sessizce kesiyordu), JSON şeması bir dilbilgisine çevrilir, böylece küçük modeller bile geçerli JSON
  yazar. **Önce düşünsün** (düşünebilen modellerde) modelin düşünmesini açar; varsayılan kapalıdır (daha hızlı).
- **LM Studio** ilk istekten önce modeli seçilen bağlamla yükler (`/api/v1/models/load`); daha küçük bağlamla yüklenmiş bir model yeniden
  yüklenir. İstekler JSON şemasıyla OpenAI uyumlu API'sine gider.
- **Ekran kartında tek model:** bir görsel ya da ses modeli kartı isteyince program Ollama'dan ya da LM Studio'dan dil modelini
  indirmesini ister ve model sunucunun listesinden çıkıp kartın belleği boşalana kadar bekler.
- **Ekran kartı belleği yetmezse:** Ollama karta sığmayan kısmı kendiliğinden ana belleğe koyar (çalışır ama yavaşlar). Kayıtlı bir
  Ollama'da **Bağlantıyı dene**, bellekteki her modelin kaç GB'ının kartta, kaç GB'ının ana bellekte olduğunu gösterir; günlük de her
  yanıttan sonra aynısını yazar. LM Studio kartta ne kadarının duracağına kendisi karar verir; model sığmıyorsa LM Studio'da modelin
  ayarlarından *GPU Offload*'u düşür ya da bir kez `lms load <model> --gpu 0.5` ile yükle (0 ile 1 arası bir pay). Daha küçük bir model,
  daha küçük bir niceleme ya da daha küçük bir bağlam da işe yarar.
- Bozuk JSON yazan zayıf yerel modellere aynı istek en fazla iki kez daha gönderilir; yine olmazsa adım açık bir hatayla durur.

### Kendi sunucun yoksa: programın kendi Ollama'sı

Ayarlar → **Yerel yapay zekâ**, *Ollama (TM Concept)*'i, yani programa ait bir Ollama kopyasını kurar ve ona önerilen metin modellerini
indirir (ekran kartı sınıfına göre seçilir; her biri boyutuyla ve kartına sığıp sığmadığıyla gösterilir). Bu sayfadaki her şeyden
ayrıdır: **Bu bilgisayarda bulunanlar** altında hiç çıkmaz, yalnız 127.0.0.1'de kendine ait bir portta dinler (11534 ya da sıradaki boş
port, asla 11434 değil), modellerini programın veri klasöründe tutar ve yalnız modellerinden biri kullanılınca başlar. Modelleri metin
adımlarında kendiliğinden çıkar; burada eklemen gereken bir şey yok. Kaldırmak için Ayarlar → **Depolama**'yı kullan.

## Anahtarı ekledikten sonra

Ayarlar → **Modeller**: kullandığın her adım için bir model seç (konsept, video kodu, görsel istemi, görsel, online seslendirme, anlamsal
tekrar denetimi). Hiçbiri kendiliğinden seçilmez; "Önerilen" rozeti iyi seçenekleri gösterir. Değişen bir fiyat
aynı sayfadan düzeltilir.
