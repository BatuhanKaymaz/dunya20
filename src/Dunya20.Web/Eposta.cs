using System.Net;
using System.Net.Mail;

namespace Dunya20.Web;

/// <summary>E-posta gönderimi. Yayında SMTP, geliştirmede dosyaya yazılır; testlerde değiştirilir.</summary>
public interface IEpostaGondericisi
{
    Task GonderAsync(string kime, string konu, string govde);
}

/// <summary>Ayarlanan SMTP sunucusu (Brevo, Resend, Gmail SMTP vb.) üzerinden gönderir.</summary>
public sealed class SmtpEposta(IConfiguration c) : IEpostaGondericisi
{
    public async Task GonderAsync(string kime, string konu, string govde)
    {
        using var istemci = new SmtpClient(c["Eposta:Sunucu"], int.TryParse(c["Eposta:Port"], out var p) ? p : 587)
        {
            EnableSsl = !string.Equals(c["Eposta:SSL"], "false", StringComparison.OrdinalIgnoreCase),
            Credentials = string.IsNullOrEmpty(c["Eposta:Kullanici"]) ? null : new NetworkCredential(c["Eposta:Kullanici"], c["Eposta:Sifre"]),
            Timeout = 15000,
        };
        using var ileti = new MailMessage(c["Eposta:Gonderen"]!, kime, konu, govde) { BodyEncoding = System.Text.Encoding.UTF8, SubjectEncoding = System.Text.Encoding.UTF8 };
        await istemci.SendMailAsync(ileti);
    }
}

/// <summary>Geliştirme: e-postayı göndermek yerine eposta-kutusu klasörüne yazar ve günlüğe bağlantıyı basar.</summary>
public sealed class DosyaEposta(IWebHostEnvironment ortam, ILogger<DosyaEposta> log) : IEpostaGondericisi
{
    public async Task GonderAsync(string kime, string konu, string govde)
    {
        var klasor = Path.Combine(ortam.ContentRootPath, "eposta-kutusu"); Directory.CreateDirectory(klasor);
        var guvenli = new string(kime.Select(ch => char.IsLetterOrDigit(ch) || ch is '.' or '@' or '-' ? ch : '_').ToArray());
        await File.WriteAllTextAsync(Path.Combine(klasor, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{guvenli}.txt"), $"Kime: {kime}\nKonu: {konu}\n\n{govde}\n");
        log.LogInformation("E-posta (dosyaya yazıldı) → {Kime}: {Konu}\n{Govde}", kime, konu, govde);
    }
}
