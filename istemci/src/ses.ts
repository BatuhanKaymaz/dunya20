import { Room, RoomEvent, Track } from "livekit-client";
import { gonder } from "./api";
import { avatar } from "./gorunum";
import { h } from "./h";

type Kisi = { id: string; ad: string; konusuyor: boolean; mikrofon: boolean; ben: boolean };

export class Ses {
  readonly kok: HTMLElement;
  private oda: Room | null = null;
  private govde = h("div");
  private hata = h("p", { sinif: "hata", role: "alert" });
  private hoparlor = h("div", { hidden: true });

  constructor() {
    this.kok = h("section", { sinif: "panel" }, h("h2", null, "Sesli ateş başı"), this.govde, this.hata, this.hoparlor);
    this.ciz(null, true);
  }

  private ciz(kisiler: Kisi[] | null, konusabilir: boolean, bekliyor = false) {
    if (!kisiler) {
      this.govde.replaceChildren(h("button", { disabled: bekliyor, onclick: () => this.katil() }, bekliyor ? "Bağlanıyor…" : "🎙 Sesli sohbete katıl"));
      return;
    }
    const ben = kisiler.find((k) => k.ben);
    const liste = h("ul", { sinif: "liste" }, ...kisiler.map((k) => h("li", { sinif: k.konusuyor ? "konusuyor" : "" }, h("span", { sinif: "kim" }, avatar(k.ad), "@" + k.ad + (k.ben ? " (sen)" : "")), h("small", { sinif: "not" }, k.konusuyor ? "konuşuyor" : k.mikrofon ? "mikrofon açık" : "dinliyor"))));
    const dugmeler = h("div", { sinif: "sefsatir" },
      konusabilir ? h("button", { onclick: () => this.oda?.localParticipant.setMicrophoneEnabled(!ben?.mikrofon).catch(() => (this.hata.textContent = "Mikrofon açılamadı.")) }, ben?.mikrofon ? "Mikrofonu kapat" : "Mikrofonu aç") : null,
      h("button", { sinif: "ikincil", onclick: () => this.oda?.disconnect() }, "Sesten ayrıl"));
    this.govde.replaceChildren(liste, ...(konusabilir ? [] : [h("p", { sinif: "hata" }, "Susturuldun: dinleyebilirsin ama konuşamazsın.")]), dugmeler);
  }

  private async katil() {
    this.hata.textContent = ""; this.ciz(null, true, true);
    const j = await gonder<any>("/api/ses/jeton");
    if (!j.ok) { this.hata.textContent = j.veri?.hata ?? "Bağlanılamadı."; this.ciz(null, true); return; }
    const r = new Room();
    const guncelle = () => {
      const hepsi = [r.localParticipant, ...r.remoteParticipants.values()];
      this.ciz(hepsi.map((p) => ({ id: p.identity, ad: p.name ?? "?", konusuyor: p.isSpeaking, mikrofon: p.isMicrophoneEnabled, ben: p === r.localParticipant })), r.localParticipant.permissions?.canPublish !== false);
    };
    for (const olay of [RoomEvent.ParticipantConnected, RoomEvent.ParticipantDisconnected, RoomEvent.ActiveSpeakersChanged, RoomEvent.TrackMuted, RoomEvent.TrackUnmuted,
      RoomEvent.TrackPublished, RoomEvent.TrackUnpublished, RoomEvent.LocalTrackPublished, RoomEvent.LocalTrackUnpublished, RoomEvent.ParticipantPermissionsChanged] as const) r.on(olay, guncelle);
    r.on(RoomEvent.TrackSubscribed, (iz) => { if (iz.kind === Track.Kind.Audio) this.hoparlor.appendChild(iz.attach()); });
    r.on(RoomEvent.TrackUnsubscribed, (iz) => iz.detach().forEach((e) => e.remove()));
    r.on(RoomEvent.Disconnected, () => { this.oda = null; this.ciz(null, true); });
    try {
      await r.connect(j.veri.url, j.veri.jeton);
      this.oda = r; await r.startAudio(); guncelle();
      if (r.localParticipant.permissions?.canPublish !== false) await r.localParticipant.setMicrophoneEnabled(true);
      guncelle();
    } catch { this.hata.textContent = this.oda ? "Mikrofon açılamadı; dinleyici olarak bağlısın." : "Sesli sohbete bağlanılamadı."; if (!this.oda) this.ciz(null, true); }
  }

  durdur() { this.oda?.disconnect(); }
}
