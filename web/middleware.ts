import { createServerClient } from "@supabase/ssr";
import { NextResponse, type NextRequest } from "next/server";

export async function middleware(istek: NextRequest) {
  let yanit = NextResponse.next({ request: istek });
  const sb = createServerClient(process.env.NEXT_PUBLIC_SUPABASE_URL!, process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!, {
    cookieOptions: { httpOnly: true, sameSite: "lax", secure: process.env.NODE_ENV === "production" },
    cookies: {
      getAll: () => istek.cookies.getAll(),
      setAll: (liste) => {
        liste.forEach(({ name, value }) => istek.cookies.set(name, value));
        yanit = NextResponse.next({ request: istek });
        liste.forEach(({ name, value, options }) => yanit.cookies.set(name, value, options));
      },
    },
  });
  await sb.auth.getUser();
  return yanit;
}
export const config = { matcher: ["/((?!_next/static|_next/image|favicon.ico).*)"] };
