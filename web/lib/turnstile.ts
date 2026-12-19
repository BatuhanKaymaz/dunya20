export async function turnstileGecerli(jeton: string, ip: string) {
  const yanit = await fetch("https://challenges.cloudflare.com/turnstile/v0/siteverify", {
    method: "POST",
    body: new URLSearchParams({ secret: process.env.TURNSTILE_SECRET_KEY!, response: jeton, remoteip: ip }),
  });
  return ((await yanit.json()) as { success: boolean }).success;
}
