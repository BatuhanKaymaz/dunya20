// Admin hesabını bir kez oluşturur. Şifre terminalde sorulur; dosyaya ya da argümana yazılmaz.
// Kullanım (web klasöründe): node scripts/admin-olustur.mjs
import { createClient } from "@supabase/supabase-js";
import { createInterface } from "node:readline";
import { Writable } from "node:stream";

process.loadEnvFile(".env.local");
let gizle = false;
const cikti = new Writable({ write(parca, _, bitti) { if (!gizle) process.stdout.write(parca); bitti(); } });
const rl = createInterface({ input: process.stdin, output: cikti, terminal: true });
const sor = (soru) => new Promise((coz) => { rl.question(soru, (c) => { gizle = false; process.stdout.write("\n"); coz(c); }); gizle = true; });

const eposta = await new Promise((coz) => rl.question("Admin e-postası: ", (c) => { process.stdout.write("\n"); coz(c.trim().toLowerCase()); }));
const sifre = await sor("Admin şifresi (en az 10 karakter): ");
const tekrar = await sor("Şifre tekrar: ");
rl.close();
if (sifre.length < 10 || sifre !== tekrar) { console.error("Şifreler uyuşmuyor ya da 10 karakterden kısa."); process.exit(1); }

const sb = createClient(process.env.NEXT_PUBLIC_SUPABASE_URL, process.env.SUPABASE_SERVICE_ROLE_KEY, { auth: { persistSession: false } });
const ad = "admin";
const { data, error } = await sb.auth.admin.createUser({ email: eposta, password: sifre, email_confirm: true });
if (error) { console.error("Hesap oluşturulamadı (zaten var olabilir):", error.message); process.exit(1); }
const profil = await sb.from("profiller").insert({ id: data.user.id, kullanici: ad, admin: true });
if (profil.error) { await sb.auth.admin.deleteUser(data.user.id); console.error(profil.error.message); process.exit(1); }
console.log(`Admin hazır: ${ad}`);
