import { NextResponse, type NextRequest } from "next/server";
import { sunucuIstemci } from "@/lib/supabase/server";

export async function GET(istek: NextRequest) {
  const kod = istek.nextUrl.searchParams.get("code");
  const tamam = kod && !(await (await sunucuIstemci()).auth.exchangeCodeForSession(kod)).error;
  return NextResponse.redirect(new URL(tamam ? "/sifre" : "/sifremi-unuttum?gecersiz=1", istek.url));
}
