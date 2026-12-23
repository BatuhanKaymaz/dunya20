namespace Dunya20.Web;

/// <summary>Yayın ortamında (Production) başlamadan önce tehlikeli ayarları yakalar: demo şifreleri, kısa şifreler, geliştirme anahtarları.</summary>
public static class UretimKontrolu
{
    static readonly string[] BilinenZayifSifreler = ["gezinti-sifresi-1", "deneme-sifresi-1", "yonetici-test-sifresi-1"];

    public static List<string> Hatalar(IConfiguration c)
    {
        var hatalar = new List<string>();
        var yoneticiVar = (c.GetSection("Yonetici:Adlar").Get<string[]>() ?? []).Length > 0;
        var sifre = c["Yonetici:Sifre"];
        if (yoneticiVar && string.IsNullOrEmpty(sifre)) hatalar.Add("Yonetici:Adlar var ama Yonetici:Sifre ayarlanmamış (ortam değişkeni Yonetici__Sifre).");
        else if (!string.IsNullOrEmpty(sifre) && (sifre.Length < 12 || BilinenZayifSifreler.Contains(sifre))) hatalar.Add("Yonetici:Sifre en az 12 karakter olmalı ve demo şifrelerinden biri olmamalı.");
        if (c["Yayin:EpostaZorunlu"] != "false" && (string.IsNullOrEmpty(c["Eposta:Sunucu"]) || string.IsNullOrEmpty(c["Eposta:Gonderen"]))) hatalar.Add("Eposta:Sunucu ve Eposta:Gonderen ayarlanmalı (doğrulama ve şifre sıfırlama e-postaları için SMTP).");
        if (!string.IsNullOrEmpty(c["LiveKit:Url"]))
        {
            if (c["LiveKit:ApiKey"] is null or "devkey") hatalar.Add("LiveKit:ApiKey geliştirme anahtarı (devkey) olamaz.");
            var gizli = c["LiveKit:ApiSecret"];
            if (string.IsNullOrEmpty(gizli) || gizli.Length < 32 || gizli.StartsWith("dunya20-yerel")) hatalar.Add("LiveKit:ApiSecret en az 32 karakter olmalı ve geliştirme anahtarı olmamalı.");
        }
        return hatalar;
    }
}
