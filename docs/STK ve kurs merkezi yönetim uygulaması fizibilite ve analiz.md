# STK ve kurs merkezi yönetim uygulaması: fizibilite ve analiz

Dec 12, 2026 · @Ozan

## Yönetici özeti

Fikir mantıklı ve uygulanabilir, ama tek koşulla: ürün "Odoo + Meetup" olmaya çalışmamalı. Değer, üye–aidat–etkinlik–not dörtlüsünü tek ve beyaz etiketli (white-label) bir mobil uygulamada toplamaktan geliyor. Muhasebe, stok ve tam sosyal medya otomasyonu hazır araçlara bırakılmalı.

- **Gerçek darboğaz yazılım eksikliği değil, dağınıklık.** Aidat elden ya da havaleyle toplanıyor, kayıtlar Google Form ve WhatsApp'ta, içerik Instagram'da kalıyor, web siteleri güncel değil. İlk sürüm bu dört işi tek yerde toplarsa kazanç büyük olur.
- **Hazır alternatifler var ama hiçbiri bu karışımı Türkçe, düşük maliyetle ve Türkiye ödeme altyapısıyla sunmuyor.** Heylo ve Meetup topluluk odaklı, Odoo ERP odaklı, Magicline/Eversports stüdyo odaklı ve Almanya'ya göre.
- **Sosyal medya entegrasyonu kısmen mümkün.** Uygulamadan Instagram, Facebook ve YouTube'a resmi API ile yayın yapılabilir. WhatsApp Durum ve kanallara API ile yayın yok. X her gönderi için ücret alıyor. Doğru model: uygulama ana kaynak olur, diğer kanallara tek tıkla yayınlar veya taslak hazırlar.
- **Bildirim için Firebase'e doğrudan bağlanmak gerekmiyor.** Expo push servisi ücretsiz ve arka planda FCM/APNs kullanıyor. Kullanıcıya özel sıklık ayarı uygulama içinde, sunucu tarafında kurulur.
- **Önerilen yol:** Tek repo (monorepo), tek backend, kurum başına tema ve ayar dosyası. Pilot önce Aktif Felsefe'nin Eskişehir şubesinde, sonra Budox. İlk sürüm 4–5 ayda, tek geliştirici ve yarı zamanlı tempoyla mümkün.
- **Maliyet:** Kurum başına aylık 0–30 € altyapı gideri. Bu, "masrafları karşılayan" küçük bir abonelikle sürdürülebilir. Asıl maliyet geliştirici zamanı ve destek.
- **İsim önerisi:** Halka (ayrıntılar en sonda).

## Mevcut durum: Aktif Felsefe, GEA ve Budox

Üç yapının da web sitelerinde online kayıt, ödeme ya da bağış altyapısı yok. Kayıt formla, telefonla veya şubeye gelerek yapılıyor. Aidat ve ödeme süreçleri dışarıdan görünmüyor, bu yüzden aşağıdaki tablo web sitelerinde görünenleri ve senin anlattıklarını birleştiriyor.

| Kurum | Yapı | Ölçek | Web ve içerik | Kayıt ve ödeme | Sosyal medya |
| --- | --- | --- | --- | --- | --- |
| [Aktif Felsefe](https://www.aktiffelsefe.org/) | Dernek, 1989'dan beri, genel merkez Ankara | Sitede 12 şube ve 5 temsilcilik yazıyor, menüde 17 birim var, sayılar tutarsız. 35. yıl festivaline 566, Dünya Felsefe Günü'ne 792 kişi katılmış | Merkez site ve her şubenin ayrı WordPress sitesi. [Eskişehir şubesinde](https://aktiffelsefeeskisehir.org/) "Son Paylaşılanlar" 2021'de kalmış, etkinlik takvimi yok | Bazı etkinliklerde Google Form, seminerlere şubeye gelerek katılım. Online ödeme ve bağış yok | Merkez ve her şubenin ayrı Facebook, X, Instagram, YouTube hesabı. Merkez sitedeki sosyal linkler ana sayfaya dönüyor |
| [GEA](https://gea.org.tr/) | Aktif Felsefe'ye bağlı gönüllü arama kurtarma, ekoloji ve insani yardım grubu (1994) | BM INSARAG üyesi, 2022'de hafif USAR ekibi olarak akredite | Ayrı site, faaliyet raporları ve eğitim duyuruları | KVKK onaylı bülten formu ve gönüllülük başvuru bağlantısı. Bağış ya da ödeme bilgisi yok | Facebook, X, Instagram, LinkedIn, YouTube |
| [Budox](https://budox.de/) | Dövüş sanatları kurs merkezi, işletme | 2–3 şube. Sitede yalnızca Nienburg/Weser adresi görünüyor | Taekwon-Do, kick-thai boks, boks, MMA, özsavunma, kadın ve çocuk grupları. "Events" menüsü boş | Ücretsiz deneme dersi formu, kayıt için iletişim sayfası. Fiyat ve online ödeme yok | Facebook ve Instagram (@budoxsportpark) |

Üçünde ortak olan tablo şu: İçerik üretimi Instagram'da canlı, web siteleri geride kalıyor. Üye ilişkisi WhatsApp ve yüz yüze yürüyor. Kayıt, aidat ve katılım verisi tek yerde tutulmuyor.

Aktif Felsefe'nin web sitesinde dernekle ilgisi olmayan online kumarhane bağlantıları ve metinleri var. Bu büyük olasılıkla ele geçirilmiş bir WordPress eklentisi ya da teması. Uygulamadan bağımsız olarak hemen temizlenmesi gerekiyor; arama motoru itibarını ve ziyaretçi güvenliğini etkiliyor.

## Darboğazlar ve değer önerisi

En büyük kazanç aidat tahsilatı ve katılımcı takibinden gelir; içerik dağıtımı ikinci sırada. Aşağıdaki tablo bugünkü işleyişi ve yeni sistemin her birine etkisini gösteriyor.

| İşleyiş | Bugün | Yeni sistemde | Etki |
| --- | --- | --- | --- |
| Aidat ve kurs ücreti | Elden, havale, hatırlatma WhatsApp'tan | Kartla otomatik tahsilat (TR: iyzico/PayTR, DE: Stripe + SEPA), otomatik hatırlatma, ödenmeyenler listesi | Gönüllünün en sevmediği işi büyük ölçüde kaldırır. Komisyon yeni bir gider kalemi |
| Üye kaydı ve takibi | Form, Excel, kişisel hafıza | Tek üye kartı: kayıt, katılım geçmişi, seviye, mentör notları | Kişi kaybı azalır, devir teslim kolaylaşır |
| Etkinlik ve kurs kaydı | Google Form, telefon, şubeye gelme | Public / private / referanslı etkinlik, kontenjan, bekleme listesi, QR ile yoklama | Katılım verisi ilk kez ölçülebilir hale gelir |
| İçerik ve duyuru | Instagram'a yükleme, ardından elle Facebook, WhatsApp; web sitesi güncellenmiyor | Uygulamaya bir kez gir, web sayfası otomatik, IG/FB/YT'ye tek tıkla yayın, WhatsApp için hazır metin | Web siteleri kendiliğinden güncel kalır. Gönüllünün iş yükü artmaz, azalır |
| Ürün satışı ve sipariş | Yüz yüze, sipariş takibi yok | Basit katalog, ön sipariş, tedarikçi siparişi kaydı | Küçük ama somut gelir artışı |
| Resmi yükümlülükler | Kişisel takvim | Beyanname, genel kurul, vergi, sigorta tarihleri için hatırlatıcı | Ceza ve gecikme riski azalır |

**Mentör notu tasarımı:** Önerdiğin iki-üç seçim kutusu doğru ölçek. Her üye kartında üç alan yeterli: maddi durum (ödüyor / gecikiyor / burslu), devam eğilimi (düzenli / azalan / kopma riski) ve gelişim seviyesi (kurum kendi basamaklarını tanımlar). Yanına isteğe bağlı kısa bir not ve tarih. Bu alanlar üyeye görünmez; yalnızca yetkili roller görür.

## Roller ve erişim modeli

Dokuz rolü tek bir merdiven gibi tasarlamak yerine iki ayrı eksene bölmek daha sağlam. Biri kişinin kurumla ilişkisini, diğeri sistemde neyi yönetebildiğini anlatır. Böylece bir gönüllü aynı anda finans yetkilisi olabilir, bir hoca ise üye olmadan editör olabilir.

**1. eksen: Üyelik durumu** (herkesin tam olarak bir değeri var)

| Durum | Kim | Ne yapabilir |
| --- | --- | --- |
| Misafir | Uygulamayı indiren, hesap açmamış ya da yalnızca e-postayla kayıtlı kişi | Günlük içerik, bülten, public etkinliklere başvuru, ürün siparişi |
| Katılımcı | Bir kursa ya da seminere kayıtlı, üye değil | Kayıtlı olduğu kurs ve etkinlikler, ücret ödeme, kendi katılım geçmişi |
| Üye | Aidatı olan kayıtlı üye | Private etkinlikler, aidat, gelişim ekranı, referansla misafir davet etme |
| Gönüllü | Sorumluluk almış üye (asistan, mentör, hoca) | Üyeye ek olarak: atandığı grupların yoklaması ve mentör notları |

**2. eksen: Yönetim yetkileri** (sıfır ya da birden çok olabilir, her biri bir şubeye veya tüm kuruma bağlanır)

| Yetki | Kapsadığı işler |
| --- | --- |
| Editör | İçerik, etkinlik ve kurs oluşturma, üye kartını güncelleme |
| Finans | Aidat planları, tahsilat, bağış, iade, dışa aktarım, resmi tarih hatırlatıcıları |
| Yönetici (admin) | Rol atama, etkinlik onayı, şube ve alt kuruluş (ör. GEA) yönetimi |
| Sistem yöneticisi | Entegrasyon anahtarları, bildirim ayarları, yedekler, kullanım raporları |
| Sahip | Kurumun hesabı, abonelik, tüm yetkiler, veri silme |

Üç tasarım kararı bu modeli çalışır kılar:

- **Kapsam:** Her yetki bir birime bağlanır (genel merkez, şube ya da alt kuruluş). Eskişehir'in editörü Ankara'nın içeriğini düzenleyemez.
- **Görünürlük:** Etkinlik ve içerik için üç seviye yeterli: public, private (belirli durum veya seviyedekiler) ve referanslı (bir üyenin davet ettiği misafir). Seviye şartı kurum tarafından tanımlanır.
- **Hassas veri:** Mentör notları ve maddi durum alanı kişisel veridir. KVKK ve DSGVO açısından amacı açıkça yazılmalı, üyeye aydınlatma metninde bildirilmeli ve yalnızca gönüllü ve üstü rollere açılmalı. Sağlık bilgisi (sakatlık, kronik rahatsızlık) için serbest metin alanı açılmamalı.

## Modüller: MVP ve sonrası

İlk sürüm dört modülü içermeli: üye kartı, etkinlik ve kurs, aidat ve ödeme, içerik ve bildirim. Gerisi pilot kurumun gerçek kullanımına göre sıraya girmeli. Muhasebe ve fatura gibi işler uygulamada yapılmamalı; dışa aktarım yeterli.

| Modül | Kapsam | Aşama | Not |
| --- | --- | --- | --- |
| Kimlik ve roller | Giriş (e-posta kodu, Google, Apple), iki eksenli roller, şube kapsamı | MVP | iOS'ta Google girişi sunulursa Apple'ın gizlilik şartlarını karşılayan bir seçenek de gerekir; pratikte Apple ile giriş |
| Üye kartı | Profil, durum, seviye, katılım geçmişi, mentör notları | MVP | Üç seçim kutusu + kısa not |
| Etkinlik ve kurs | Public / private / referanslı, kontenjan, bekleme listesi, QR yoklama, tekrar eden dersler | MVP | Fight night gibi büyük etkinlikte bilet = ödeme + QR |
| Aidat ve ödeme | Aidat planları, kartla tahsilat, havale eşleştirme, hatırlatma, makbuz | MVP | TR ve DE için farklı ödeme sağlayıcı |
| İçerik ve bülten | Haber, duyuru, "günün içeriği" havuzu ve zamanlayıcı | MVP | Misafir modu bunun üzerine kurulur |
| Bildirimler | Push, kullanıcı bazında kategori ve sıklık ayarı, sessiz saatler | MVP | Ayrıntı "Bildirimler" bölümünde |
| Web yayını | Kurum başına otomatik etkinlik ve haber sayfası, WordPress'e gömülebilir widget | v2 | Şube sitelerinin güncel kalmasını sağlar |
| Sosyal medya yayını | IG, FB, YouTube'a doğrudan yayın; X ve WhatsApp için paylaşım metni | v2 | Ayrıntı bir sonraki bölümde |
| AI ile içerik | Fotoğraf veya videodan başlık, metin, hashtag önerisi; çeviri; günün sözü havuzu üretimi | v2 | Editör onayı olmadan yayın yok |
| Ürün ve sipariş | Katalog, ön sipariş, stok adedi, tedarikçi siparişi | v2 | Etkinlik kantini için de kullanılır |
| Resmi takvim | Beyanname, genel kurul, vergi, sigorta, sertifika yenileme hatırlatıcıları | v2 | Basit, yararı yüksek |
| Raporlar | Aidat tahsilat oranı, katılım, kopma riski listesi, CSV dışa aktarım | v2 | Muhasebeciye ve denetçiye veri |
| Kişisel gelişim | Üyenin kendi ilerleme ekranı, rozetler, seviye geçmişi | v3 | Kurum seviyeleri tanımladıktan sonra |
| Mini uygulamalar | Meditasyon zamanlayıcı, nefes egzersizi, poomsae adım kartı, konsantrasyon oyunu | v3 | Eklenti olarak; kurum açıp kapatır |
| Muhasebe ve fatura | Çift taraflı kayıt, e-fatura, bordro | Kapsam dışı | Mevcut muhasebe yazılımına dışa aktarım |

Mini uygulamalar için en ucuz yol, her birini ayrı bir ekran paketi olarak yazmak ve kurum ayarında açıp kapatmak. Dövüş simülatörü gibi grafik ağırlıklı bir oyun ise ayrı bir proje büyüklüğünde. Başlangıçta meditasyon ve nefes gibi basit, metin ve zamanlayıcıya dayalı olanlar daha mantıklı.

## Sosyal medya entegrasyonu fizibilitesi

Uygulamayı içeriğin ana kaynağı yapmak mümkün ve doğru yön. Instagram, Facebook ve YouTube'a resmi API ile otomatik yayın yapılabiliyor. WhatsApp kanal ve Durum için resmi bir yayın API'si yok, X ise gönderi başına ücret alıyor. Bu yüzden her kanal için farklı bir yol gerekiyor.

| Kanal | Uygulamadan otomatik yayın | Koşul ve sınır | Öneri |
| --- | --- | --- | --- |
| Instagram | Evet: fotoğraf, video, Reels, carousel | Profesyonel (işletme veya içerik üretici) hesap gerekir. Meta'nın belgeleri hesap başına 24 saatte 100 API gönderisi diyor, bazı sayfalarda 50 yazıyor ([Meta](https://developers.facebook.com/docs/instagram-platform/content-publishing/)) | Doğrudan yayın. Günde 2 gönderi sınırın çok altında |
| Facebook sayfası | Evet | Gönderi sayısı sınırı yok, çağrı sayısı sınırı var | Doğrudan yayın, Instagram ile aynı Meta bağlantısı |
| YouTube | Evet | Proje başına varsayılan kota: günde 100 video yüklemesi ([Google](https://developers.google.com/youtube/data/determine_quota_cost)). Denetimden geçmemiş projelerin yüklediği videolar özel (private) kalır; herkese açık yayın için Google'ın uyumluluk denetimi gerekir | Doğrudan yükleme, denetim ilk yıl içinde başlatılmalı |
| X | Teknik olarak evet | Abonelik yok, gönderi başına 0,015 $, link içeren gönderi 0,20 $ ([X](https://docs.x.com/x-api/getting-started/pricing)) | Başlangıçta telefonun paylaşım menüsüyle hazır metin. Kurum isterse ücretli otomatik yayın açılır |
| WhatsApp kanal ve Durum | Hayır | Meta'nın Cloud API'si kanalları desteklemiyor; bunu yapan araçlar resmi olmayan yollar kullanıyor ve hesap kapatılma riski taşıyor | Tek dokunuşla paylaşım menüsü: metin + görsel hazır gelir, gönüllü yalnızca kanalı seçer |
| WhatsApp mesaj | Evet, Cloud API ile | Mesaj başına ücretli şablon mesajlar; Türkiye 2024'ten beri açık | Gerek yok: push bildirim ücretsiz |
| Web sitesi | Evet | Kendi API'miz | Kurum sayfası + WordPress'e gömülebilir etkinlik ve haber kutusu |

### Önerilen iş akışı

1. Gönüllü uygulamada fotoğraf veya video çeker, kısa bir not yazar.
2. AI, kanal başına metin önerir: Instagram için hashtagli kısa metin, Facebook ve web için uzun metin, WhatsApp için tek paragraf.
3. Gönüllü önizlemeye bakar, gerekirse düzeltir ve kanalları işaretler. Yetkisi yoksa içerik editör onayına düşer.
4. Sistem uygulama akışına, web sayfasına, Instagram'a, Facebook'a ve YouTube'a yayınlar. Zamanlanmış yayın da mümkün.
5. X ve WhatsApp için paylaşım menüsü açılır; metin ve görsel hazır gelir.

Bu akışta gönüllünün bugünkü işi (Instagram'a yükle, sonra Facebook ve WhatsApp'a ayrı ayrı at) tek bir girişe iner. İş yükü artmaz, azalır.

### Ters yön: Instagram'dan uygulamaya

Instagram'da doğrudan paylaşım yapmaya devam eden ekipler için kurumun kendi gönderilerini API ile okuyup uygulama akışına ve web sayfasına çekmek de mümkün. Bu, alışkanlığı değiştirmeden ilk günden değer üretir. Pilotun ilk ayında bu yön daha kolay benimsenebilir.

### Teknik ve idari ön koşullar

- **Tek platform uygulaması:** Meta ve Google'da bir kez geliştirici uygulaması açılır. Her kurum kendi hesaplarını OAuth ile bağlar. Meta'nın uygulama incelemesi ve işletme doğrulaması platform sahibi için bir kerelik iştir; birkaç hafta sürebilir.
- **Hazır bileşen seçeneği:** [Postiz](https://github.com/gitroomhq/postiz-app) açık kaynaklı bir zamanlayıcı ve 30'dan fazla kanalı destekliyor. Yan servis olarak kullanılabilir, ama lisansı AGPL-3.0: değiştirilip ağ üzerinden sunulursa kaynak açılmalı. Kendi API entegrasyonunu yazmak Instagram, Facebook ve YouTube için birkaç haftalık iş; yalnızca bu üçü gerekiyorsa kendi entegrasyon daha sade.
- **Token yönetimi:** Bağlantılar süresi dolduğunda kopar. Sistem yöneticisine "bağlantı yenilenmeli" uyarısı MVP'de olmalı.

## Bildirimler

Expo'nun push servisi yeterli ve ücretsiz; Firebase SDK'sı yazmana gerek yok. Expo arka planda Android için FCM'yi, iOS için APNs'i kullanıyor. Yine de bir Firebase projesi açıp FCM kimlik bilgisini EAS'a yüklemen gerekiyor ([Expo](https://docs.expo.dev/push-notifications/overview/)). Bu bir kerelik ayar.

- **Maliyet:** Expo push ücretsiz, mesaj başına ücret yok. FCM de ücretsiz.
- **Geliştirme notu:** Expo Go, SDK 53'ten beri Android'de push'u desteklemiyor. Senin kullandığın development build ve APK yöntemi bu yüzden zaten doğru yol.
- **Bağımlılık riski:** Expo token'ı yalnızca Expo servisiyle çalışır. İleride doğrudan FCM/APNs'e geçmek istersen cihazın yerel token'ını da bazı alıp saklamak geçişi kolaylaştırır.

### Sıklığı kullanıcının ayarlaması

Telefonun kendi ayarı uygulama bazında aç/kapat ile sınırlı, doğru. Sıklık ayarı bu yüzden uygulamanın içinde ve sunucu tarafında kurulur: kullanıcı tercihleri veritabanında tutulur, sunucu bildirimi göndermeden önce bu tercihlere bakar.

| Kategori | Varsayılan | Kullanıcının seçenekleri |
| --- | --- | --- |
| Günün içeriği (söz, filozof, hareket, kitap) | Günde 1, sabah | Günlük / haftada birkaç / haftalık özet / kapalı, saat seçimi |
| Etkinlik duyurusu | Katılabileceği etkinlikler, anında | Anında / haftalık özet / kapalı, ilgi alanı filtresi |
| Etkinlik hatırlatıcı | Kayıtlı olduğu etkinlikten 1 gün ve 2 saat önce | Zamanları seçmek, kapatmak |
| Aidat ve ödeme | Vadesinden 3 gün önce ve vade günü | Kapatılamaz, yalnızca saat |
| Kurum duyurusu | Anında | Kapatılamaz (kritik duyurular için) |

Üç ek ayrıntı deneyimi belirgin şekilde iyileştirir:

- **Sessiz saatler:** Varsayılan 22:00–08:00. Bu aralığa düşen bildirimler sabaha ertelenir.
- **Android bildirim kanalları:** Her kategori ayrı bir Android kanalı olarak tanımlanırsa kullanıcı telefon ayarlarından da kategori bazında kapatabilir.
- **Özet işi:** "Haftalık özet" seçenler için bildirimler biriktirilir ve zamanlanmış bir arka plan işiyle tek bildirimde gönderilir.

Uygulamayı indirmeyen misafirler için aynı içerik e-posta bülteni olarak da gönderilebilir. Ücretsiz katmanı olan bir e-posta servisi bu ölçekte yeterli.

## Ödeme, mağaza kuralları ve mevzuat

Aidat, kurs ve etkinlik ödemeleri uygulama içinden kartla alınabilir ve Apple/Google komisyonu ödenmez. Bağış ve beyaz etiket yayın ise mağaza kurallarına göre ayrı tasarlanmalı. Bu bölüm hukuki görüş yerine geçmez; dernek tarafı bir mali müşavir veya avukatla teyit edilmeli.

### Mağaza kuralları (App Store ve Google Play)

- **Yüz yüze hizmet ödemeleri:** Apple, uygulama dışında tüketilen fiziksel mal ve hizmetler için uygulama içi satın alma yerine kart gibi başka yöntemlerin kullanılmasını şart koşuyor ([3.1.3(e)](https://developer.apple.com/app-store/review/guidelines/)). Kurs, etkinlik bileti ve aidat bu kapsamda. %15–30 mağaza komisyonu yok.
- **Dijital içerik:** Uygulamada ücretli dijital içerik (ücretli meditasyon serisi gibi) açılırsa uygulama içi satın alma zorunlu olur ([3.1.1](https://developer.apple.com/app-store/review/guidelines/)). Mini uygulamalar ve günlük içerik bu yüzden ücretsiz kalmalı.
- **Bağış:** Apple'ın onayladığı bir kar amacı gütmeyen kuruluş değilse bağış uygulama dışında, tarayıcı veya SMS ile alınmalı ([3.2.2](https://developer.apple.com/app-store/review/guidelines/)). Pratik çözüm: "Bağış yap" düğmesi kurumun web sayfasındaki bağış formunu tarayıcıda açar.
- **Beyaz etiket:** Hazır şablondan üretilen uygulamalar, içerik sahibi kurum tarafından kendi geliştirici hesabıyla gönderilmedikçe reddediliyor. İkinci kabul edilen yol, tüm kurumları tek uygulamada bir "kurum seçici" ile sunmak ([4.2.6](https://developer.apple.com/app-store/review/guidelines/)). Bu, mimariyi doğrudan etkileyen bir karar ("Teknik mimari" bölümü).

### Türkiye (Aktif Felsefe, GEA)

| Konu | Durum | Uygulamaya yansıması |
| --- | --- | --- |
| Gelir belgesi | Dernek gelirleri alındı belgesiyle toplanır; banka aracılığıyla toplanan gelirde dekont veya hesap özeti alındı belgesi yerine geçer ([5253 s. Kanun, md. 11](https://www.lexpera.com.tr/mevzuat/kanunlar/dernekler-kanunu-5253)) | Her tahsilata işlem numaralı makbuz, aylık mutabakat raporu. DERBİS'te e-alındı belgesi modülü var; otomatik entegrasyon yerine dışa aktarım |
| Bağış | Derneğin kendi web sitesi üzerinden bağış kabulü Yardım Toplama Kanunu kapsamında sayılmıyor ([STİGM görüşü, Muhasebe News aktarımı](https://www.muhasebenews.com/?p=77188)) | Bağış formu derneğin kendi alan adında dursun. Mobil uygulamanın aynı statüde sayılıp sayılmadığı Sivil Toplumla İlişkiler'e sorulmalı |
| Sanal POS | PayTR %2,19'dan, iyzico işletmeye özel oran ve işlem başına sabit ücret. TCMB'nin Aralık 2026 için peşin işlemde azami üye işyeri komisyonu %3,39 ([TCMB](https://www.tcmb.gov.tr/wps/wcm/connect/ebe32165-bf61-4bde-b7c8-45ca1ad4775b/%C3%9Cye+%C4%B0%C5%9Fyerlerine+Uygulanacak+Azami+Komisyon+Oranlar%C4%B1+Aral%C4%B1k+2026.pdf?MOD=AJPERES)) | Her kurum kendi sanal POS hesabını bağlar; para doğrudan kurumun hesabına gider, platform paraya dokunmaz |
| Kişisel veri | KVKK: aydınlatma metni, pazarlama bildirimleri için açık rıza, verinin Türkiye dışına aktarımı kuralları | Sunucu ve veritabanı bölgesi bilinçli seçilmeli, aydınlatma metni kayıt ekranında |

### Almanya (Budox)

| Konu | Durum | Uygulamaya yansıması |
| --- | --- | --- |
| Tahsilat | Almanya'da düzenli ödemede SEPA otomatik ödeme (Lastschrift) yaygın. Stripe'ta işlem başına 0,35 € ([Stripe](https://stripe.com/gr/pricing)) | Aylık kurs ücreti için SEPA, etkinlik bileti için kart |
| Kişisel veri | DSGVO; AB içinde barındırma tercih edilir | Budox verisi AB bölgesinde tutulmalı |
| Nakit satış | Elektronik kasa kullanılıyorsa Almanya'da sertifikalı güvenlik modülü (TSE) gerekiyor | Fight night kantininde uygulama kasa olarak kullanılmamalı; kartlı ön sipariş ve mevcut kasa yeterli |
| Fatura | Ticari işletme olduğu için fatura muhasebe programından kesilir | CSV/DATEV uyumlu dışa aktarım v2'de |

## Teknik mimari

Tek repo, tek backend ve tek veritabanı yeterli; kurumlar verinin içinde ayrışır (çok kiracılı yapı). Mobil taraf için Expo (React Native) en uygun seçim: zaten kullandığın araç, iOS ve Android tek kod tabanı, yönetim paneliyle aynı dil (TypeScript) ve mağaza onayı beklemeden güncelleme (EAS Update).

&#91;embedded content: Sistem mimarisi · istemciler, ortak backend, dış servisler\]

Tüm istemciler aynı API'ye bağlanır. Ödeme webhook'ları API'ye döner; bildirim ve sosyal medya yayını arka plan işlerinden çıkar.

### Dağıtım: tek uygulama mu, kurum başına uygulama mı?

Apple'ın beyaz etiket kuralı (4.2.6) bu kararı belirliyor. İki yol var ve ikisi aynı kod tabanından çıkabilir:

| Seçenek | Nasıl | Artı | Eksi |
| --- | --- | --- | --- |
| A. Tek ortak uygulama | Mağazada tek uygulama; kullanıcı kurumunu seçer veya davet linkiyle doğrudan kendi kurumuna düşer. Logo, renk, menü ve modüller kurum ayarından çalışma anında yüklenir | Tek mağaza kaydı, tek inceleme, yeni kurum eklemek dakikalar sürer, Apple kurallarına uygun | Mağazada kurumun kendi adı görünmez |
| B. Kuruma özel derleme | Aynı kod, EAS "app variants" ile kurumun adı, ikonu ve paket kimliğiyle derlenir; kurum kendi geliştirici hesabından yayınlar | Kurumun markasıyla mağazada yer alır | Her kurum için Apple (yıllık) ve Google (tek seferlik) geliştirici ücreti, ayrı inceleme ve sürüm takibi |

**Öneri:** A ile başla. B'yi isteyen ve masrafını karşılayabilen kurumlara sonradan aç. İki pilot kurum (TR ve DE) A ile rahatça çalışır.

### Backend: .NET ve PostgreSQL

Backend ASP.NET Core ve PostgreSQL üzerine kurulur. En güçlü olduğun ekosistem, iş kuralları tek yerde toplanır ve bir satıcıya bağlı kalınmaz.

| Katman | Seçim | Not |
| --- | --- | --- |
| API | ASP.NET Core, EF Core | OpenAPI tanımından TypeScript istemcisi üretilir; mobil ve panel aynı tipleri kullanır |
| Kimlik | ASP.NET Core Identity veya OpenIddict | E-posta kodu, Google ve Apple ile giriş |
| Kurum ayrımı | EF Core genel sorgu filtreleri + PostgreSQL RLS | Filtre uygulama katmanında, RLS ikinci güvenlik katı |
| Arka plan işleri | Hangfire (PostgreSQL depolamalı) | Bildirim, özet, sosyal yayın, hatırlatma, token yenileme |
| Dosya | S3 uyumlu nesne deposu | İmzalı URL ile istemciden doğrudan yükleme |
| Barındırma | AB'de tek sanal sunucu, Docker Compose | Büyüyünce yönetilen PostgreSQL'e geçilebilir |

Bu yolda kimlik, yedek, güncelleme ve izleme senin sorumluluğunda. Bakım yükünü düşük tutmak için ilk günden sunucu dışına günlük yedek ve geri yükleme provası, otomatik güvenlik güncellemeleri ve basit bir çalışma süresi izlemesi kurulmalı.

### Repo yapısı

```
halka/
  apps/
    mobile/         Expo uygulaması (iOS, Android)
    admin/          Web yönetim paneli (editör, finans, admin)
    site/           Kurum başına public sayfa + WordPress kutusu
  packages/
    api-client/     OpenAPI'den üretilen TypeScript istemcisi
    ui/             Tema motoru, bileşenler
    modules/        Mini uygulamalar (meditasyon, nefes, poomsae)
  backend/
    src/Halka.Api/             ASP.NET Core API
    src/Halka.Domain/          İş kuralları, roller
    src/Halka.Infrastructure/  EF Core, ödeme ve sosyal medya istemcileri
    src/Halka.Worker/          Hangfire işleri
    tests/
  deploy/           Docker Compose, yedek betikleri
  tenants/          Kurum ayarları: tema, modüller, diller
```

### Kurum ayrımı ve tema

- Her kayıtta `org_id` ve gerekiyorsa `unit_id` (şube veya alt kuruluş). EF Core sorgu filtreleri ve ikinci kat olarak PostgreSQL RLS bir kullanıcının yalnızca yetkili olduğu birimleri görmesini sağlar.
- Tema ve modül ayarı kurum kaydında JSON olarak tutulur: renkler, logo, yazı tipi, açık modüller, varsayılan dil (TR, DE, EN).
- Ödeme sağlayıcısı ve sosyal medya anahtarları kurum bazında şifreli saklanır. Para hiçbir zaman platformun hesabından geçmez.

### AI içerik

Metin önerisi, çeviri ve "günün içeriği" havuzu için bir LLM API'si sunucu tarafında çağrılır. Kurum başına aylık kullanım sınırı konur ve üretilen her içerik editör onayından geçer.

### Neden Kotlin veya Flutter değil

Kotlin yalnızca Android'i kapsar; iOS için ikinci bir kod tabanı gerekir. Flutter teknik olarak uygun ama web paneli TypeScript olunca .NET'in yanına üçüncü bir dil ekler. Expo ile mobil ve web paneli aynı dili ve API'den üretilen aynı tipleri paylaşır.

## Maliyet analizi

Platformun sabit altyapı gideri ayda yaklaşık 25–60 $ ile başlar ve bu tutar ilk kurumlar arasında paylaşılır. Kurumların asıl yeni gideri ödeme komisyonu; asıl tasarruf ise gönüllü zamanı ve kaybedilen aidat.

### Bugünkü maliyet (görünmeyen kalemler dahil)

- **Para olarak:** Her şube için ayrı alan adı ve WordPress barındırma, ara sıra tasarım ve web desteği. Araçların çoğu (Instagram, WhatsApp, Google Form) ücretsiz.
- **Zaman olarak:** Aidat hatırlatma ve elden tahsilat, aynı içeriği 3–4 kanala ayrı ayrı yükleme, kayıt formlarını Excel'e taşıma, devir tesliminde kaybolan bilgi.
- **Gelir kaybı olarak:** Takip edilemeyen gecikmiş aidatlar, haber alınamayan etkinlikler yüzünden düşen katılım, güncel olmayan web siteleri yüzünden gelmeyen yeni kişiler.

Bu kalemlerin gerçek büyüklüğü keşif görüşmelerinde ölçülmeli ("Yol haritası", Faz 0).

### Yeni sistemin platform gideri (aylık, tüm kurumlar için ortak)

| Kalem | Tutar | Not |
| --- | --- | --- |
| Sanal sunucu, yedek alanı, nesne deposu (AB) | Yaklaşık 10–25 € (tahmin) | API, PostgreSQL ve Hangfire tek sunucuda. Hetzner 2026'da iki kez zam yaptı, küçük planlarda stok sınırlı ([Hetzner](https://docs.hetzner.com/general/infrastructure-and-availability/price-adjustment/)) |
| Expo EAS | 0–19 $ + kullanım | Ücretsiz planda sınırlı ve düşük öncelikli derleme; Starter 19 $/ay ([Expo](https://expo.dev/pricing)) |
| Push bildirim | 0 | Expo ve FCM ücretsiz |
| Apple ve Google geliştirici hesabı | Apple yıllık 99 $ (ayda \~8 $), Google tek seferlik 25 $ | Seçenek B'de her kurum kendi hesabını öder |
| AI içerik | Kurum başına üst sınırla, birkaç $ (tahmin) | Kullanıma göre; sınır kurum ayarında |
| E-posta bülteni | 0 (ücretsiz katman) | Bu ölçekte yeterli |
| Alan adı, izleme, yedek | Ayda birkaç $ |  |
| **Toplam** | **Yaklaşık 25–60 $** | 5 kurumda kurum başına 5–12 $ |

### Kurum bazında değişken giderler

| Kalem | Tutar |
| --- | --- |
| Türkiye kartlı tahsilat | Sanal POS komisyonu; PayTR %2,19'dan başlıyor, yasal üst sınır Aralık 2026'da peşin işlem için %3,39 |
| Almanya SEPA tahsilat | İşlem başına 0,35 € (Stripe) |
| X otomatik yayın (isteğe bağlı) | Link içeren gönderi başına 0,20 $; günde 2 gönderiyle ayda \~12 $ |

Örnek: 200 üyeli bir şube aylık 500 TL aidatı kartla toplarsa aylık ciro 100.000 TL, %2,5 komisyonla 2.500 TL olur. Bu tutar, tahsilat oranındaki küçük bir artışla (örneğin 5 kişinin daha düzenli ödemesiyle) karşılanır. Üyeye havale seçeneği açık bırakılırsa komisyon yalnızca kartı tercih edenler için doğar.

### Abonelik modeli

Masrafı karşılama hedefiyle iki sade model:

- **Sabit:** Kurum başına aylık 10–20 € (şube sayısından bağımsız). Tahmin etmesi kolay.
- **Aktif üyeye göre:** Aylık aktif üye başına küçük bir tutar ve düşük bir taban. Büyüyen kurum daha çok öder.

Platformun paraya dokunmaması (her kurum kendi sanal POS'unu bağlar) işlemden pay almayı zorlaştırır ama ödeme kuruluşu lisansı gerektirmez. Bu yüzden ücret işlem payı yerine abonelik olarak alınmalı.

### Geliştirme maliyeti

En büyük kalem senin zamanın. MVP'nin tek kişi, yarı zamanlı tempoyla 4–5 ay süreceği tahmini; destek ve bakım için kalıcı olarak haftada birkaç saat ayrılması gerekiyor. Kurum sayısı arttıkça destek yükü teknik işten daha belirleyici olur.

## Alternatiflerle karşılaştırma

Hazır araçların her biri ihtiyacın bir parçasını iyi karşılıyor; hiçbiri çok şubeli bir derneği, Türkiye ödeme altyapısını ve misafirlere açık içeriği birlikte kapsamıyor. Budox tek başına değerlendirilirse Almanya'daki stüdyo yazılımları ciddi bir alternatif.

| Araç | Odak | Fiyat | Güçlü yanı | Bu ihtiyaç için eksiği |
| --- | --- | --- | --- | --- |
| [Spond](https://www.spond.com/) | Kulüp ve takım yönetimi | Ücretsiz; gelir yalnızca ödeme işlem ücretinden (Stripe) | Üye kaydı, etkinlik, aidat ve düzenli ödeme tek uygulamada | Spor takımı mantığı; Türk sanal POS'u yok; içerik ve misafir modu yok |
| [Heylo](https://www.heylo.com/) | Topluluk grupları, şube yapısı | Temel kullanım ücretsiz, ödemelerden küçük pay; çok şubeli kurumlara özel fiyat | Şube şablonu, ortak üyelik, etkinlik ve sohbet | ABD odaklı, Türkçe ve Türkiye ödemesi yok |
| [Meetup](https://www.meetup.com/) | Etkinlik keşfi | Organizatör aboneliği ücretli, ülkeye göre değişiyor | Yeni katılımcı bulma | Veri platformda kalıyor, üye takibi ve private etkinlik zayıf |
| [Odoo](https://www.odoo.com/pricing) | ERP | Tek uygulama ücretsiz; Standard kullanıcı başına aylık 31,10 $ (yıllık), Community sürümü kendi sunucunda ücretsiz | Muhasebe, stok, ürün, satın alma | Ağır kurulum; gönüllü için karmaşık; mobil üye deneyimi ve içerik zayıf |
| [Eversports Manager](https://www.eversportsmanager.com/pricing) | Stüdyo ve kurs (DACH) | Aylık 49–229 €, rezervasyon sayısına göre, 99 € kurulum | Ders rezervasyonu, üyelik sözleşmesi, SEPA | Dernek yapısı ve içerik yok; Budox için uygun, Aktif Felsefe için değil |
| [Magicline](https://www.magicline.com/it/prezzi) | Spor salonu | 25 üyeye kadar ücretsiz, Basic aylık 189 € | Sözleşme, giriş kontrolü, kasa | Kurs merkezi için ağır ve pahalı |
| Dernekcell, Aidatım vb. | Türkiye'de aidat takibi | Kuruluşa göre | Türkçe, aidat ve makbuz | Etkinlik, içerik, şube ve rol yapısı sınırlı |
| [Postiz](https://github.com/gitroomhq/postiz-app) | Sosyal medya zamanlayıcı | Açık kaynak, kendi sunucunda ücretsiz | 30'dan fazla kanal, AI | Yalnızca içerik; üye ve ödeme yok |

Fiyatlar Aralık 2026 itibarıyla ilgili sayfalardan ya da karşılaştırma sitelerinden alındı; ülkeye ve plana göre değişir.

### Geliştirmek ya da hazır araçla başlamak

Dürüst bir değerlendirme: Spond veya Heylo ile 1–2 aylık ücretsiz bir deneme, kurumların gerçekten dijital aidat ve kayıt kullanıp kullanmayacağını sana sıfır kodla gösterir. Benimsenirse eksik kalan parçalar (Türkiye ödemesi, şube ve rol yapısı, misafir içeriği, mentör notları, sosyal medya akışı) kendi uygulamanın gerekçesi olur. Benimsenmezse sorun yazılımda değil alışkanlıktadır ve bunu geliştirmeye başlamadan öğrenmiş olursun.

## Riskler

En büyük risk teknik değil: gönüllülerin ve üyelerin uygulamayı benimsemesi ve tek geliştiricinin destek yükü. Kapsamın "Odoo + Meetup" büyüklüğüne kayması bu iki riski birlikte büyütür.

| Risk | Olasılık | Etki | Önlem |
| --- | --- | --- | --- |
| Gönüllüler ve üyeler WhatsApp'tan vazgeçmez | Yüksek | Yüksek | Ters yön entegrasyonu (Instagram'dan içe aktarım), WhatsApp paylaşım menüsü, ilk günden somut kazanç (aidat hatırlatmasını sistem yapsın) |
| Karar merkezi belirsiz: genel merkez mi, şube mi? | Orta | Yüksek | Pilot için tek şubenin yönetiminden yazılı onay; genel merkeze aynı anda bilgi |
| Kapsamın büyümesi | Yüksek | Yüksek | MVP dört modül; muhasebe kapsam dışı; her yeni özellik pilot verisiyle gerekçelendirilir |
| Tek geliştirici, destek ve bakım yükü | Yüksek | Orta | Otomatik yedek ve izleme, EAS ile derleme, sistem yöneticisi rolünü kurum içinde bir gönüllüye vermek, yazılı SSS |
| Apple'ın beyaz etiket kuralıyla ret | Orta | Orta | Seçenek A (tek ortak uygulama, kurum seçici) |
| Meta veya X API kurallarının değişmesi | Orta | Düşük | Sosyal yayın çekirdek özellik değil; paylaşım menüsü her zaman yedek |
| Kişisel veri ihlali | Düşük | Yüksek | RLS, en az yetki, mentör notlarında sınırlı alan, düzenli yedek, KVKK/DSGVO metinleri |
| Dernek gelir belgesi ve bağış mevzuatına uyumsuzluk | Orta | Orta | Mali müşavir görüşü, işlem numaralı makbuz, bağışın derneğin kendi alan adında alınması |
| Kurumun abonelik ücretini ödeyememesi | Orta | Düşük | Ücretsiz küçük kurum katmanı ve sponsor kurum modeli; sabit gider zaten düşük |

Ayrı bir not: Aktif Felsefe'nin web sitesindeki kumar bağlantıları sitenin ele geçirildiğine işaret ediyor. Uygulama projesinden bağımsız, hemen ilgilenilmesi gereken bir güvenlik konusu ve kuruma değer katmanın hızlı bir yolu.

## Yol haritası

Pilot bitmeden ikinci kuruma veya v2 özelliklerine geçilmemeli. Her fazın sonunda bir karar noktası var; ölçüt tutmazsa bir sonraki faza geçilmez.

&#91;embedded content: Yol haritası · 5 faz, 4 karar noktası\]

Faz 0'da ölçülmesi gerekenler: şube başına aktif üye ve katılımcı sayısı, aidatın bugün kaçının zamanında toplandığı, gönüllülerin haftada bu işlere kaç saat verdiği ve kimin karar verici olduğu. Faz 2'nin kullanım ölçütü bu verilere göre pilot başlamadan yazılı olarak belirlenmeli.

## Soru-cevap

Kurum yöneticileriyle konuşurken gelmesi muhtemel sorular ve kısa cevapları.

**Sistem genel merkez adına mı kurulur, şube adına mı?**\
Kurum (Aktif Felsefe) tek kayıt, şubeler ve GEA onun altında birim olarak tanımlanır. Pilot tek şubeyle başlasa da veri modeli baştan bu hiyerarşiye göre kurulmalı.

**Üyeler uygulamayı indirmek zorunda mı?**\
Hayır. Etkinlik kaydı, ödeme ve bülten web linkiyle ve e-postayla da çalışmalı. Uygulama bildirim ve kişisel ekran için bir artı.

**Mevcut üye listesi nasıl aktarılır?**\
Excel veya CSV içe aktarma ile. Üyeler davet e-postası ya da SMS'le hesaplarını sahiplenir; bu sırada aydınlatma metnini onaylar.

**Havaleyle ödeyen üyeler ne olacak?**\
Havale seçeneği kalır. Her üyeye bir ödeme referans kodu verilir; finans yetkilisi gelen havaleyi tek tıkla eşleştirir. Kart zorunlu değil.

**Çocuk öğrenciler (Budox çocuk grupları) nasıl yönetilir?** Veli hesabı üzerinden. Hesabı ve ödemeyi veli yönetir, çocuğun verisi en azında tutulur, veli onayı alınır. Çocuğa doğrudan bildirim ve mesaj gitmez.

**Fight night gibi büyük etkinliklerde bilet ve giriş nasıl olur?** Kartla ödenen bilet QR kod olarak gelir. Girişte görevli uygulamayla okutur; bağlantı zayıfsa bilet listesi önceden telefona indirilir.

**Veri kimin, kurum ayrılırsa ne olur?**\
Veri kurumundur. Kurum her zaman tüm verisini dışa aktarabilir; ayrılışın ardından belirli bir süre sonra veri silinir. Bu taahhüt sözleşmede yazılı olmalı.

**Geliştirici projeyi bırakırsa kurumlar ne yapar?**\
En güçlü güvence çekirdeği açık kaynak (örneğin AGPL) yayınlamak. Kar amacı gütmeyen kurumlar için bu bir güven unsuru; barındırma ve destek ücretli hizmet olarak kalabilir.

**Uygulama kaç dilde olmalı?**\
Başta Türkçe, Almanca ve İngilizce. Metinler ilk günden çeviri dosyalarında tutulursa yeni dil eklemek ucuzdur.

**Üyelere "seviye" ve "kopma riski" gibi etiketler vermek sorun yaratır mı?** Bu alanlar üyeye görünmemeli ve yalnızca yetkili kişilere açık olmalı. Üyenin kendi gelişim ekranında ise yalnızca kendi katılımı ve kurumun resmi seviyeleri görünür.

**Ürünler online satılabilir mi?**\
Evet. Fiziksel ürün olduğu için kartla ödenir, mağaza komisyonu yok. Başlangıçta şubeden teslim almak kargodan daha basit.

**Neden yalnızca web uygulaması (PWA) değil?**\
Yönetim paneli zaten web. Üye tarafında ise mağaza varlığı, güvenilir push bildirim ve kamera ile QR okuma mobil uygulamada daha sorunsuz.

**Hocaların ve gönüllülerin ödemeleri de sistemde mi olacak?** Hayır. Bordro ve hoca ödemesi muhasebe konusu; kapsam dışında kalmalı. Sistem yalnızca ders sayısı raporu verebilir.

**Bu proje ne zaman kendini çevirir?**\
Amacı kâr değil. Kurum başına 10–15 €'luk abonelikle 5 civarı kurum altyapı giderini karşılar; geliştirici emek değeri bunun dışında kalır.

## İsim önerileri

Önerim **Halka**. Hem bir arada duran insanları hem de ringi çağırıyor; kısa, Türkçe karakter içermiyor ve Almanca konuşanlar rahat telaffuz ediyor. App Store'da "halka" adında başka bir uygulama olduğu için mağaza adı "Halka – Topluluk" gibi bir ekle kullanılmalı.

| İsim | Anlamı | Telaffuz (TR / DE) | Uyumu | Dikkat |
| --- | --- | --- | --- | --- |
| Halka | Çember, halka, ring | Kolay / kolay | Felsefe çalışma halkası ve dövüş ringini aynı anda karşılıyor | App Store'da aynı adlı bir uygulama var; ekli ad gerekli |
| Meydan | Buluşma yeri, kamusal alan | Kolay / kolay | Public, private ve referanslı katılımın buluştuğu yer fikri | Genel bir kelime; alan adı bulmak zor olabilir |
| Kervan | Birlikte yol alan topluluk | Kolay / tanıdık (Karawane) | Gelişim yolculuğu ve seviye fikriyle uyumlu | Lojistik çağrışımı olabilir |
| Agora | Antik Yunan'da halkın toplandığı meydan | Kolay / kolay | Felsefe tarafına çok uygun | Teknoloji dünyasında çok kullanılıyor; marka çakışması riski yüksek |
| Ilmek | Düğüm, bağ | Kolay / orta | "Kurulan bağlar" vurgusuna uygun | Daha az bilinen kelime |
| Kolektif | Birlikte üretenler | Kolay / kolay (Kollektiv) | STK ruhuna uygun | Çok genel; ayırt ediciliği düşük |

Karar vermeden önce seçilen isim için App Store ve Google Play'de arama, alan adı (.app, .org.tr, .de) ve marka tescili (TürkPatent, EUIPO) kontrol edilmeli.

## Kaynaklar

- [Aktif Felsefe](https://www.aktiffelsefe.org/), [Aktif Felsefe Eskişehir](https://aktiffelsefeeskisehir.org/), [GEA](https://gea.org.tr/), [Budox](https://budox.de/)
- [Meta: Instagram içerik yayınlama](https://developers.facebook.com/docs/instagram-platform/content-publishing/)
- [Google: YouTube Data API kota maliyetleri](https://developers.google.com/youtube/data/determine_quota_cost)
- [X API fiyatlandırma](https://docs.x.com/x-api/getting-started/pricing)
- [Expo push bildirimleri](https://docs.expo.dev/push-notifications/overview/), [Expo fiyatlandırma](https://expo.dev/pricing)
- [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/)
- [Dernekler Kanunu 5253](https://www.lexpera.com.tr/mevzuat/kanunlar/dernekler-kanunu-5253), [STİGM bağış ve yardım toplama SSS (Muhasebe News)](https://www.muhasebenews.com/?p=77188)
- [TCMB azami üye işyeri komisyon oranları, Aralık 2026](https://www.tcmb.gov.tr/wps/wcm/connect/ebe32165-bf61-4bde-b7c8-45ca1ad4775b/%C3%9Cye+%C4%B0%C5%9Fyerlerine+Uygulanacak+Azami+Komisyon+Oranlar%C4%B1+Aral%C4%B1k+2026.pdf?MOD=AJPERES), [Sanal POS oranları 2026 (Karekod)](https://www.karekod.org/blog/sanal-pos-komisyon-oranlari/)
- [Stripe fiyatlandırma](https://stripe.com/gr/pricing), [Hetzner fiyat değişikliği](https://docs.hetzner.com/general/infrastructure-and-availability/price-adjustment/)
- [Spond ödeme ücretleri](https://help.spond.com/app/en/articles/118091-payments-costs-in-the-spond-app), [Heylo](https://www.heylo.com/), [Odoo fiyatlandırma](https://www.odoo.com/pricing), [Eversports Manager](https://www.eversportsmanager.com/pricing), [Magicline](https://www.magicline.com/it/prezzi), [Postiz](https://github.com/gitroomhq/postiz-app)
