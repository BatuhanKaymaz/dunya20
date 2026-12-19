import { expect, test } from "vitest";
import { sesJetonu } from "@/lib/ses";

const govde = (jwt: string) => JSON.parse(Buffer.from(jwt.split(".")[1], "base64url").toString());

test("jeton yalnızca o odaya girer ve konuşabilir", async () => {
  const g = govde(await sesJetonu(7, { id: "u1", ad: "ali", susturuldu: false }));
  expect(g.video).toMatchObject({ roomJoin: true, room: "oda-7", canPublish: true, canPublishData: false });
  expect(g.sub).toBe("u1");
  expect(g.exp - g.nbf).toBeLessThanOrEqual(60);
});
test("susturulan üyenin jetonu konuşturmaz", async () => {
  const g = govde(await sesJetonu(7, { id: "u2", ad: "veli", susturuldu: true }));
  expect(g.video.canPublish).toBe(false);
});
