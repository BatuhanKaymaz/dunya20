using Livekit.Server.Sdk.Dotnet;

namespace Dunya20.Web;

/// <summary>Canlı sesli odayı etkiler (susturma, sesten düşürme). Servis kapalıysa sessizce geçer.</summary>
public interface ISesYonetimi
{
    Task SusturAsync(int oda, Guid kim, bool sustur);
    Task CikarAsync(int oda, Guid kim);
}

public static class SesAyari
{
    public static string OdaAdi(int oda) => $"oda-{oda}";

    /// <summary>Kısa ömürlü katılma jetonu; susturulanın yayın izni yoktur.</summary>
    public static string Jeton(IConfiguration c, int oda, Guid kim, string ad, bool susturuldu) =>
        new AccessToken(c["LiveKit:ApiKey"], c["LiveKit:ApiSecret"])
            .WithIdentity(kim.ToString()).WithName(ad).WithTtl(TimeSpan.FromSeconds(60))
            .WithGrants(new VideoGrants { RoomJoin = true, Room = OdaAdi(oda), CanPublish = !susturuldu, CanSubscribe = true, CanPublishData = false })
            .ToJwt();
}

public sealed class LiveKitSes(IConfiguration c, ILogger<LiveKitSes> log) : ISesYonetimi
{
    RoomServiceClient? Istemci() =>
        string.IsNullOrEmpty(c["LiveKit:Url"]) ? null
            : new RoomServiceClient(c["LiveKit:Url"]!.Replace("ws", "http"), c["LiveKit:ApiKey"], c["LiveKit:ApiSecret"]);

    async Task Dene(Func<RoomServiceClient, Task> yap)
    {
        try { if (Istemci() is { } s) await yap(s); }
        catch (Exception e) { log.LogDebug(e, "Sesli oda işlemi yapılamadı (kişi seste olmayabilir)."); }
    }

    public Task SusturAsync(int oda, Guid kim, bool sustur) => Dene(s => s.UpdateParticipant(new UpdateParticipantRequest
    { Room = SesAyari.OdaAdi(oda), Identity = kim.ToString(), Permission = new ParticipantPermission { CanPublish = !sustur, CanSubscribe = true, CanPublishData = false } }));

    public Task CikarAsync(int oda, Guid kim) => Dene(s => s.RemoveParticipant(new RoomParticipantIdentity { Room = SesAyari.OdaAdi(oda), Identity = kim.ToString() }));
}
