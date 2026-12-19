import type { Metadata, Viewport } from "next";
import { Baloo_2, Nunito } from "next/font/google";
import "./globals.css";

const baslik = Baloo_2({ subsets: ["latin", "latin-ext"], variable: "--baslik" });
const govde = Nunito({ subsets: ["latin", "latin-ext"], variable: "--govde" });

export const metadata: Metadata = { title: "Dünya 2.0", description: "Topluluk oylamalı medeniyet kurma oyunu" };
export const viewport: Viewport = { width: "device-width", initialScale: 1 };

export default function Kok({ children }: { children: React.ReactNode }) {
  return <html lang="tr" className={`${baslik.variable} ${govde.variable}`}><body>{children}</body></html>;
}
