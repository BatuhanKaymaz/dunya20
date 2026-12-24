# E-posta kurulumu (gerçek sunucu)

Oyun e-postayı iki iş için kullanır: hesap doğrulama ve "şifremi unuttum". **Giriş için e-posta doğrulaması şart değildir**: doğrulanmamış hesaplar ve eski deneme hesapları (deneme01–20) olduğu gibi çalışmaya devam eder. E-posta gönderilemezse kayıt da engellenmez.

## Güvenli sıra
1. Aşağıdaki ayarları Render → dunya20 → Environment bölümüne ekleyin. `Yayin__EpostaZorunlu=false` satırını **silmeyin** (e-posta ayarı eksik kalsa bile site açılır).
2. Siteyi yeniden başlattıktan sonra yönetici hesabıyla girin, yönetim panelindeki **✉ E-posta ayarı** kutusunda "✅ Ayarlı" yazmasını bekleyin ve **Test iletisi gönder** ile kendi adresinize deneme yapın.
3. Test iletisi geldiyse tamam. Gelmezse panel hata sebebini yazar (şifre yanlış, sunucu adı hatalı vb.).

## Render ortam değişkenleri
| Ad | Değer (örnek) |
|---|---|
| `Eposta__Sunucu` | `smtp-relay.brevo.com` |
| `Eposta__Port` | `587` |
| `Eposta__Kullanici` | sağlayıcının verdiği SMTP kullanıcı adı |
| `Eposta__Sifre` | sağlayıcının verdiği SMTP anahtarı (gizli) |
| `Eposta__Gonderen` | `no-reply@dunya20.com.tr` (doğrulanmış gönderen adresi) |
| `SiteAdresi` | `https://dunya20.onrender.com` (e-postadaki bağlantıların adresi) |

## Sağlayıcı seçenekleri
- **Brevo (önerilen, ücretsiz günde 300 e-posta):** hesap aç → *Senders, Domains* bölümünden `dunya20.com.tr` alan adını ekle → Brevo'nun verdiği SPF/DKIM (TXT) kayıtlarını Cloudflare DNS'e gir → "Doğrulandı" olunca gönderen olarak `no-reply@dunya20.com.tr` kullan. *SMTP & API* sayfasından SMTP anahtarını al.
- **Gmail (hızlı deneme):** `Eposta__Sunucu=smtp.gmail.com`, port `587`, kullanıcı Gmail adresin, şifre olarak 2 adımlı doğrulama açıkken oluşturulan **uygulama şifresi**; gönderen aynı Gmail adresi. Günlük sınır düşüktür, kalıcı çözüm değildir.

Sırlar (SMTP anahtarı vb.) yalnızca Render ortam değişkenlerine yazılır; depoya, sohbete ya da ekran görüntüsüne konmaz.
