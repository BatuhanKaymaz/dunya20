// Yalnızca sunucuda: sesli sohbet (LiveKit) jetonu ve moderasyon.
import { AccessToken, RoomServiceClient } from "livekit-server-sdk";

export const odaAdi = (oda: number) => `oda-${oda}`;

/** Kısa ömürlü katılma jetonu. Bağlanınca LiveKit kendisi yeniler. */
export async function sesJetonu(oda: number, uye: { id: string; ad: string; susturuldu: boolean }) {
  const j = new AccessToken(process.env.LIVEKIT_API_KEY, process.env.LIVEKIT_API_SECRET, { identity: uye.id, name: uye.ad, ttl: 60 });
  j.addGrant({ roomJoin: true, room: odaAdi(oda), canPublish: !uye.susturuldu, canSubscribe: true, canPublishData: false });
  return j.toJwt();
}

/** Odadaki canlı sesi etkiler. Kişi seste değilse ya da servis kapalıysa sessizce geçer. */
export async function sesIslemi(yap: (s: RoomServiceClient) => Promise<unknown>) {
  const url = process.env.LIVEKIT_URL;
  if (!url) return;
  try {
    await yap(new RoomServiceClient(url.replace(/^ws/, "http"), process.env.LIVEKIT_API_KEY, process.env.LIVEKIT_API_SECRET));
  } catch { /* seste değil */ }
}
