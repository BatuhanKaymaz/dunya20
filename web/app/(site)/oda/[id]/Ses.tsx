"use client";
import { Room, RoomEvent, Track } from "livekit-client";
import { useEffect, useRef, useState } from "react";
import { sesKatil } from "@/app/actions/ses";
import { Avatar } from "@/app/_b/Avatar";

type Kisi = { id: string; ad: string; konusuyor: boolean; mikrofon: boolean; ben: boolean };

export function Ses({ oda }: { oda: number }) {
  const sesOdasi = useRef<Room | null>(null);
  const hoparlor = useRef<HTMLDivElement>(null);
  const [kisiler, setKisiler] = useState<Kisi[] | null>(null);
  const [konusabilir, setKonusabilir] = useState(true);
  const [bekliyor, setBekliyor] = useState(false);
  const [hata, setHata] = useState("");

  useEffect(() => () => { sesOdasi.current?.disconnect(); }, []);

  async function katil() {
    setBekliyor(true);
    setHata("");
    const c = await sesKatil(oda);
    if (!c.jeton) { setHata(c.hata ?? "Bağlanılamadı."); setBekliyor(false); return; }
    const r = new Room();
    const guncelle = () => {
      const hepsi = [r.localParticipant, ...r.remoteParticipants.values()];
      setKisiler(hepsi.map((p) => ({ id: p.identity, ad: p.name ?? "?", konusuyor: p.isSpeaking, mikrofon: p.isMicrophoneEnabled, ben: p === r.localParticipant })));
      setKonusabilir(r.localParticipant.permissions?.canPublish !== false);
    };
    for (const olay of [RoomEvent.ParticipantConnected, RoomEvent.ParticipantDisconnected, RoomEvent.ActiveSpeakersChanged,
      RoomEvent.TrackMuted, RoomEvent.TrackUnmuted, RoomEvent.TrackPublished, RoomEvent.TrackUnpublished,
      RoomEvent.LocalTrackPublished, RoomEvent.LocalTrackUnpublished, RoomEvent.ParticipantPermissionsChanged] as const) r.on(olay, guncelle);
    r.on(RoomEvent.TrackSubscribed, (iz) => { if (iz.kind === Track.Kind.Audio) hoparlor.current?.appendChild(iz.attach()); });
    r.on(RoomEvent.TrackUnsubscribed, (iz) => iz.detach().forEach((e) => e.remove()));
    r.on(RoomEvent.Disconnected, () => { sesOdasi.current = null; setKisiler(null); });
    try {
      await r.connect(c.url!, c.jeton);
      sesOdasi.current = r;
      await r.startAudio();
      guncelle();
      if (r.localParticipant.permissions?.canPublish !== false) await r.localParticipant.setMicrophoneEnabled(true);
      guncelle();
    } catch {
      setHata(sesOdasi.current ? "Mikrofon açılamadı; dinleyici olarak bağlısın." : "Sesli sohbete bağlanılamadı.");
    }
    setBekliyor(false);
  }

  const mikrofonAcik = kisiler?.find((k) => k.ben)?.mikrofon ?? false;
  return (
    <section className="panel">
      <h2>Sesli ateş başı</h2>
      {!kisiler ? (
        <button onClick={katil} disabled={bekliyor}>{bekliyor ? "Bağlanıyor…" : "🎙 Sesli sohbete katıl"}</button>
      ) : (
        <>
          <ul className="liste">
            {kisiler.map((k) => (
              <li key={k.id} className={k.konusuyor ? "konusuyor" : ""}>
                <span className="kim"><Avatar ad={k.ad} />@{k.ad}{k.ben && " (sen)"}</span><small>{k.konusuyor ? "konuşuyor" : k.mikrofon ? "mikrofon açık" : "dinliyor"}</small>
              </li>
            ))}
          </ul>
          {!konusabilir && <p className="hata">Susturuldun: dinleyebilirsin ama konuşamazsın.</p>}
          <div className="sira">
            {konusabilir && <button onClick={() => sesOdasi.current?.localParticipant.setMicrophoneEnabled(!mikrofonAcik).catch(() => setHata("Mikrofon açılamadı."))}>{mikrofonAcik ? "Mikrofonu kapat" : "Mikrofonu aç"}</button>}
            <button className="ikincil" onClick={() => sesOdasi.current?.disconnect()}>Sesten ayrıl</button>
          </div>
        </>
      )}
      <p className="hata" role="alert">{hata}</p>
      <div ref={hoparlor} hidden />
    </section>
  );
}
