using System.Collections.Concurrent;
using Dunya20.Oyun;
using Dunya20.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Web;

/// <summary>Hangi bağlantı hangi odanın grubunda: odadan çıkarılan kişinin bağlantısını gruptan koparmak için.</summary>
public sealed class SohbetBaglantilari(IHubContext<OdaHub> hub)
{
    readonly ConcurrentDictionary<string, (Guid kim, int oda)> _baglantilar = new();
    public static string Grup(int oda) => $"oda-{oda}";
    public const string GenelGrup = "genel";                                   // odalar arası herkese açık sohbet
    public void Ekle(string baglanti, Guid kim, int oda) => _baglantilar[baglanti] = (kim, oda);
    public void Cikar(string baglanti) => _baglantilar.TryRemove(baglanti, out _);

    /// <summary>Yönetici mesajını bağlı oyunculara anında iletir (kimler boşsa herkese).</summary>
    public Task CanliAsync(IReadOnlyList<Guid>? kimler, string metin)
        => kimler is null ? hub.Clients.All.SendAsync("YoneticiMesaji", metin) : hub.Clients.Users(kimler.Select(x => x.ToString()).ToList()).SendAsync("YoneticiMesaji", metin);

    public async Task KoparAsync(Guid kim, int? oda = null)
    {
        foreach (var (id, b) in _baglantilar.ToArray().Where(x => x.Value.kim == kim && (oda is null || x.Value.oda == oda)))
        {
            await hub.Groups.RemoveFromGroupAsync(id, Grup(b.oda));
            await hub.Groups.RemoveFromGroupAsync(id, GenelGrup);
            _baglantilar.TryRemove(id, out _);
            await hub.Clients.Client(id).SendAsync("Atildin");
        }
    }
}

[Authorize]
public class OdaHub(SohbetKurallari sohbet, DunyaDb db, SohbetBaglantilari takip) : Hub
{
    Guid Kim => Guid.Parse(Context.UserIdentifier!);

    public override async Task OnConnectedAsync()
    {
        var http = Context.GetHttpContext()!;
        var origin = http.Request.Headers.Origin.ToString();
        if (origin != "" && !(Uri.TryCreate(origin, UriKind.Absolute, out var u) && u.Authority == http.Request.Host.Value)) { Context.Abort(); return; }
        var oda = await db.Oyuncular.Where(x => x.Id == Kim).Select(x => x.OdaId).SingleOrDefaultAsync();
        if (oda is null) { Context.Abort(); return; }       // odası olmayan sohbete giremez
        await Groups.AddToGroupAsync(Context.ConnectionId, SohbetBaglantilari.Grup(oda.Value));
        await Groups.AddToGroupAsync(Context.ConnectionId, SohbetBaglantilari.GenelGrup);
        takip.Ekle(Context.ConnectionId, Kim, oda.Value);
        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? e) { takip.Cikar(Context.ConnectionId); return base.OnDisconnectedAsync(e); }

    public Task Yaz(string metin) => YazKanal(metin, "oda");

    /// <summary>Kanal seçerek yazar ("oda", "atalar" ya da "genel"). SignalR varsayılan parametre desteklemediği için ayrı bir metottur.</summary>
    public async Task YazKanal(string metin, string kanal)
    {
        var (s, odaId, mesaj) = await sohbet.GonderAsync(Kim, metin, kanal);
        if (!s.Tamam) throw new HubException(s.Hata);
        await Clients.Group(mesaj!.Kanal == "genel" ? SohbetBaglantilari.GenelGrup : SohbetBaglantilari.Grup(odaId)).SendAsync("Mesaj", mesaj);
    }
}
