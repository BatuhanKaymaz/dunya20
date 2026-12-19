import { createServerClient } from "@supabase/ssr";
import { cookies } from "next/headers";

export async function sunucuIstemci() {
  const kavanoz = await cookies();
  return createServerClient(process.env.NEXT_PUBLIC_SUPABASE_URL!, process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!, {
    cookieOptions: { httpOnly: true, sameSite: "lax", secure: process.env.NODE_ENV === "production" },
    cookies: {
      getAll: () => kavanoz.getAll(),
      setAll: (liste) => {
        try { liste.forEach(({ name, value, options }) => kavanoz.set(name, value, options)); }
        catch { /* sunucu bileşeninde çerez yazılamaz; middleware yeniler */ }
      },
    },
  });
}
