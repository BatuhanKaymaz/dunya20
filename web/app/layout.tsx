import type { Metadata, Viewport } from "next";
import { Baloo_2, Cinzel, Fredoka, Alegreya_SC, Nunito } from "next/font/google";
import "./globals.css";

const baslik = Baloo_2({ subsets: ["latin", "latin-ext"], variable: "--baslik" });
const koy = Fredoka({ subsets: ["latin", "latin-ext"], variable: "--f-koy" });
const tunc = Cinzel({ subsets: ["latin", "latin-ext"], variable: "--f-tunc" });
const demir = Alegreya_SC({ subsets: ["latin", "latin-ext"], weight: ["700", "800"], variable: "--f-demir" });
const govde = Nunito({ subsets: ["latin", "latin-ext"], variable: "--govde" });

export const metadata: Metadata = { title: "Dünya 2.0", description: "Topluluk oylamalı medeniyet kurma oyunu" };
export const viewport: Viewport = { width: "device-width", initialScale: 1 };

export default function Kok({ children }: { children: React.ReactNode }) {
  return <html lang="tr" className={[baslik, koy, tunc, demir, govde].map((f) => f.variable).join(" ")}><body>{children}</body></html>;
}
