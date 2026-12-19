-- Oyun odaları: site geneli anket ve yetkiler kaldırılır, her şey odaya bağlanır. Hesaplar korunur.
drop function public.anket_listesi, public.anket_ac, public.anket_kapat, public.anket_sil, public.oy_ver, public.durum, public.oyunu_baslat,
  public.ben, public.bekleyen_uyeler, public.uye_onayla, public.uye_reddet, public.uyeler, public.gruplar, public.grup_kaydet,
  public.grup_sil, public.grup_uyeligi, public.yetkim_var, public.admin_mi, public.oturumlari_kapat;
drop table public.oylar, public.anketler, public.oyun, public.grup_uyeleri, public.yetki_gruplari;
alter table public.profiller drop column onayli, drop column dm_kodu, add column engelli boolean not null default false;

create table public.odalar (
  id bigint generated always as identity primary key,
  ad text not null check (char_length(ad) between 3 and 40),
  davetli boolean not null default false,
  onayli_giris boolean not null default false,
  davet_kodu text not null unique default upper(substr(replace(gen_random_uuid()::text,'-',''),1,10)),
  sef uuid not null references public.profiller on delete cascade,
  basladi_at timestamptz,
  kapatildi boolean not null default false,
  olusturma timestamptz not null default now()
);
create table public.oda_uyeleri (
  oda_id bigint references public.odalar on delete cascade,
  uye_id uuid references public.profiller on delete cascade,
  durum text not null check (durum in ('uye','bekliyor','cikarildi')),
  susturuldu boolean not null default false,
  katilma timestamptz not null default now(),
  primary key (oda_id, uye_id)
);
create table public.oda_gruplari (
  id bigint generated always as identity primary key,
  oda_id bigint not null references public.odalar on delete cascade,
  ad text not null check (char_length(ad) between 1 and 40),
  anket_ac boolean not null, anket_kapat boolean not null, uye_kabul boolean not null,
  mesaj_sil boolean not null, sustur boolean not null, cikar boolean not null,
  unique (oda_id, ad), unique (id, oda_id)
);
create table public.oda_grup_uyeleri (
  grup_id bigint, oda_id bigint, uye_id uuid,
  primary key (grup_id, uye_id),
  foreign key (grup_id, oda_id) references public.oda_gruplari (id, oda_id) on delete cascade,
  foreign key (oda_id, uye_id) references public.oda_uyeleri on delete cascade
);
create table public.anketler (
  id bigint generated always as identity primary key,
  oda_id bigint not null references public.odalar on delete cascade,
  soru text not null check (char_length(soru) between 1 and 200),
  secenekler text[] not null,
  acik boolean not null default true,
  acan uuid references public.profiller on delete set null
);
create unique index odada_tek_acik_anket on public.anketler (oda_id) where acik;
create table public.oylar (
  anket_id bigint references public.anketler on delete cascade,
  uye_id uuid references public.profiller on delete cascade,
  secim int not null,
  primary key (anket_id, uye_id)
);
create table public.mesajlar (
  id bigint generated always as identity primary key,
  oda_id bigint not null references public.odalar on delete cascade,
  uye_id uuid not null references public.profiller on delete cascade,
  metin text not null check (char_length(metin) between 1 and 500),
  silindi boolean not null default false,
  zaman timestamptz not null default now()
);
create index on public.mesajlar (oda_id, id desc);
create table public.sikayetler (
  id bigint generated always as identity primary key,
  oda_id bigint not null references public.odalar on delete cascade,
  eden uuid references public.profiller on delete set null,
  mesaj_id bigint references public.mesajlar on delete set null,
  neden text not null check (char_length(neden) between 3 and 300),
  cozuldu boolean not null default false,
  zaman timestamptz not null default now()
);
create table public.site_ayari (
  tek boolean primary key default true check (tek),
  karsilama text not null default 'Kendi kabileni kur, arkadaşlarını topla, birlikte yaşayın.',
  duyuru text not null default '',
  kurallar text not null default 'Saygılı ol. Küfür, taciz ve kişisel bilgi paylaşımı yasak.'
);
insert into public.site_ayari default values;
alter table public.odalar enable row level security;
alter table public.oda_uyeleri enable row level security;
alter table public.oda_gruplari enable row level security;
alter table public.oda_grup_uyeleri enable row level security;
alter table public.anketler enable row level security;
alter table public.oylar enable row level security;
alter table public.mesajlar enable row level security;
alter table public.sikayetler enable row level security;
alter table public.site_ayari enable row level security;

-- ---------- yardimcilar ----------
create function public.aktif() returns boolean language sql stable security definer set search_path = public as $$
  select exists (select 1 from profiller where id = auth.uid() and not engelli);
$$;
create function public.admin_mi() returns boolean language sql stable security definer set search_path = public as $$
  select exists (select 1 from profiller where id = auth.uid() and admin and not engelli);
$$;
create function public.sef_mi(p_oda bigint) returns boolean language sql stable security definer set search_path = public as $$
  select aktif() and exists (select 1 from odalar where id = p_oda and sef = auth.uid() and not kapatildi);
$$;
create function public.uyede_mi(p_oda bigint) returns boolean language sql stable security definer set search_path = public as $$
  select aktif() and exists (select 1 from oda_uyeleri u join odalar o on o.id = u.oda_id
    where u.oda_id = p_oda and u.uye_id = auth.uid() and u.durum = 'uye' and not o.kapatildi);
$$;
create function public.oda_yetkim(p_oda bigint, p_yetki text) returns boolean language sql stable security definer set search_path = public as $$
  select sef_mi(p_oda) or (uyede_mi(p_oda) and exists (
    select 1 from oda_grup_uyeleri u join oda_gruplari g on g.id = u.grup_id
    where u.oda_id = p_oda and u.uye_id = auth.uid() and case p_yetki
      when 'anket_ac' then g.anket_ac when 'anket_kapat' then g.anket_kapat when 'uye_kabul' then g.uye_kabul
      when 'mesaj_sil' then g.mesaj_sil when 'sustur' then g.sustur when 'cikar' then g.cikar else false end));
$$;
create function public.zorunlu_hedef(p_oda bigint, p_hedef uuid) returns void language plpgsql stable security definer set search_path = public as $$
begin
  if exists (select 1 from odalar where id = p_oda and sef = p_hedef)
     or (not sef_mi(p_oda) and exists (select 1 from oda_grup_uyeleri where oda_id = p_oda and uye_id = p_hedef)) then
    raise exception 'Bu kişiye işlem yapamazsın.';
  end if;
end $$;

-- ---------- okuma ----------
create function public.ben() returns table(kullanici text, admin boolean, engelli boolean)
language sql stable security definer set search_path = public as $$
  select kullanici, admin, engelli from profiller where id = auth.uid();
$$;
create function public.site() returns table(karsilama text, duyuru text, kurallar text)
language sql stable security definer set search_path = public as $$ select karsilama, duyuru, kurallar from site_ayari; $$;
create function public.oda_listesi() returns table(id bigint, ad text, sef text, uye_sayisi int, davetli boolean, durum text)
language sql stable security definer set search_path = public as $$
  select o.id, o.ad, p.kullanici, (select count(*)::int from oda_uyeleri x where x.oda_id = o.id and x.durum = 'uye'), o.davetli, u.durum
  from odalar o join profiller p on p.id = o.sef
  left join oda_uyeleri u on u.oda_id = o.id and u.uye_id = auth.uid() and u.durum <> 'cikarildi'
  where not o.kapatildi and (not o.davetli or u.uye_id is not null)
  order by (u.uye_id is not null) desc, o.id desc limit 100;
$$;
create function public.oda(p_oda bigint) returns jsonb language plpgsql stable security definer set search_path = public as $$
declare o odalar; d text; r jsonb; yetkiler text[];
begin
  select * into o from odalar where id = p_oda and not kapatildi;
  if o.id is null then return null; end if;
  select durum into d from oda_uyeleri where oda_id = p_oda and uye_id = auth.uid();
  if o.davetli and coalesce(d,'') not in ('uye','bekliyor') then return null; end if;
  r := jsonb_build_object('id', o.id, 'ad', o.ad, 'davetli', o.davetli, 'onayli_giris', o.onayli_giris, 'basladi', o.basladi_at is not null,
    'durum', d, 'sef', (select kullanici from profiller where id = o.sef),
    'uye_sayisi', (select count(*) from oda_uyeleri where oda_id = p_oda and durum = 'uye'));
  if not uyede_mi(p_oda) then return r; end if;
  yetkiler := array(select y from unnest(array['anket_ac','anket_kapat','uye_kabul','mesaj_sil','sustur','cikar']) y where oda_yetkim(p_oda, y));
  r := r || jsonb_build_object('sef_mi', sef_mi(p_oda), 'yetkiler', to_jsonb(yetkiler),
    'davet_kodu', case when sef_mi(p_oda) or 'uye_kabul' = any(yetkiler) then o.davet_kodu end,
    'uyeler', (select coalesce(jsonb_agg(jsonb_build_object('id', p.id, 'ad', p.kullanici, 'sef', p.id = o.sef, 'susturuldu', u.susturuldu,
        'gruplar', (select coalesce(jsonb_agg(g.grup_id), '[]') from oda_grup_uyeleri g where g.oda_id = p_oda and g.uye_id = p.id)) order by u.katilma), '[]')
      from oda_uyeleri u join profiller p on p.id = u.uye_id where u.oda_id = p_oda and u.durum = 'uye'),
    'bekleyenler', case when 'uye_kabul' = any(yetkiler) then (select coalesce(jsonb_agg(jsonb_build_object('id', p.id, 'ad', p.kullanici)), '[]')
      from oda_uyeleri u join profiller p on p.id = u.uye_id where u.oda_id = p_oda and u.durum = 'bekliyor') end,
    'gruplar', case when sef_mi(p_oda) then (select coalesce(jsonb_agg(to_jsonb(g) order by g.id), '[]') from oda_gruplari g where g.oda_id = p_oda) end,
    'anketler', (select coalesce(jsonb_agg(x.j order by x.acik desc, x.id desc), '[]') from (
      select a.id, a.acik, jsonb_build_object('id', a.id, 'soru', a.soru, 'secenekler', a.secenekler, 'acik', a.acik, 'benim_secim', v.secim,
        'sonuclar', case when not a.acik or v.secim is not null then
          (select jsonb_agg((select count(*) from oylar y where y.anket_id = a.id and y.secim = i - 1) order by i) from generate_subscripts(a.secenekler,1) i) end) j
      from anketler a left join oylar v on v.anket_id = a.id and v.uye_id = auth.uid()
      where a.oda_id = p_oda order by a.id desc limit 10) x),
    'mesajlar', (select coalesce(jsonb_agg(x.j order by x.id), '[]') from (
      select m.id, jsonb_build_object('id', m.id, 'ad', p.kullanici, 'metin', case when m.silindi then null else m.metin end, 'zaman', m.zaman) j
      from mesajlar m join profiller p on p.id = m.uye_id where m.oda_id = p_oda order by m.id desc limit 50) x));
  return r;
end $$;

-- ---------- oda ve uyelik ----------
create function public.oda_kur(p_ad text, p_davetli boolean, p_onayli boolean) returns bigint
language plpgsql security definer set search_path = public as $$
declare v bigint;
begin
  perform zorunlu(aktif());
  perform pg_advisory_xact_lock(hashtext(auth.uid()::text));
  if (select count(*) from odalar where sef = auth.uid() and not kapatildi) >= 3 then raise exception 'En fazla 3 oda kurabilirsin.'; end if;
  if char_length(btrim(p_ad)) not between 3 and 40 then raise exception 'Oda adı 3 ile 40 karakter arasında olmalı.'; end if;
  insert into odalar(ad, davetli, onayli_giris, sef) values (btrim(p_ad), p_davetli, p_onayli, auth.uid()) returning id into v;
  insert into oda_uyeleri(oda_id, uye_id, durum) values (v, auth.uid(), 'uye');
  return v;
end $$;
create function public.katil_ic(o public.odalar) returns bigint language plpgsql security definer set search_path = public as $$
declare d text;
begin
  select durum into d from oda_uyeleri where oda_id = o.id and uye_id = auth.uid();
  if d = 'cikarildi' then raise exception 'Bu odadan çıkarıldın.'; end if;
  if d is not null then return o.id; end if;
  perform pg_advisory_xact_lock(o.id);
  if (select count(*) from oda_uyeleri where oda_id = o.id and durum <> 'cikarildi') >= 100 then raise exception 'Oda dolu.'; end if;
  insert into oda_uyeleri(oda_id, uye_id, durum) values (o.id, auth.uid(), case when o.onayli_giris then 'bekliyor' else 'uye' end);
  return o.id;
end $$;
revoke all on function public.katil_ic(public.odalar) from public, anon, authenticated;
create function public.oda_katil(p_oda bigint) returns bigint language plpgsql security definer set search_path = public as $$
declare o odalar;
begin
  perform zorunlu(aktif());
  select * into o from odalar where id = p_oda and not kapatildi and not davetli;
  if o.id is null then raise exception 'Oda bulunamadı.'; end if;
  return katil_ic(o);
end $$;
create function public.davetle_katil(p_kod text) returns bigint language plpgsql security definer set search_path = public as $$
declare o odalar;
begin
  perform zorunlu(aktif());
  select * into o from odalar where davet_kodu = upper(btrim(p_kod)) and not kapatildi;
  if o.id is null then raise exception 'Davet kodu geçersiz.'; end if;
  return katil_ic(o);
end $$;
create function public.oda_ayril(p_oda bigint) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(aktif());
  if exists (select 1 from odalar where id = p_oda and sef = auth.uid()) then raise exception 'Önce şefliği devret ya da odayı sil.'; end if;
  delete from oda_uyeleri where oda_id = p_oda and uye_id = auth.uid() and durum <> 'cikarildi';
end $$;
create function public.oda_ayarla(p_oda bigint, p_ad text, p_davetli boolean, p_onayli boolean) returns void
language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(sef_mi(p_oda));
  if char_length(btrim(p_ad)) not between 3 and 40 then raise exception 'Oda adı 3 ile 40 karakter arasında olmalı.'; end if;
  update odalar set ad = btrim(p_ad), davetli = p_davetli, onayli_giris = p_onayli where id = p_oda;
end $$;
create function public.sef_devret(p_oda bigint, p_uye uuid) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(sef_mi(p_oda));
  if not exists (select 1 from oda_uyeleri u join profiller p on p.id = u.uye_id where u.oda_id = p_oda and u.uye_id = p_uye and u.durum = 'uye' and not p.engelli) then
    raise exception 'Şeflik yalnızca bir üyeye devredilebilir.'; end if;
  perform pg_advisory_xact_lock(hashtext(p_uye::text));
  if (select count(*) from odalar where sef = p_uye and not kapatildi) >= 3 then raise exception 'Bu üye zaten 3 odanın şefi.'; end if;
  update odalar set sef = p_uye where id = p_oda;
  delete from oda_grup_uyeleri where oda_id = p_oda and uye_id = p_uye;
end $$;
create function public.oda_sil(p_oda bigint) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(sef_mi(p_oda)); delete from odalar where id = p_oda; end $$;
create function public.oyunu_baslat(p_oda bigint) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(sef_mi(p_oda));
  update odalar set basladi_at = now() where id = p_oda and basladi_at is null;
  if not found then raise exception 'Oyun zaten başladı.'; end if;
end $$;
create function public.uye_kabul(p_oda bigint, p_uye uuid, p_kabul boolean) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(oda_yetkim(p_oda, 'uye_kabul'));
  if p_kabul then update oda_uyeleri set durum = 'uye' where oda_id = p_oda and uye_id = p_uye and durum = 'bekliyor';
  else delete from oda_uyeleri where oda_id = p_oda and uye_id = p_uye and durum = 'bekliyor'; end if;
end $$;
create function public.uye_cikar(p_oda bigint, p_uye uuid) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(oda_yetkim(p_oda, 'cikar'));
  perform zorunlu_hedef(p_oda, p_uye);
  delete from oda_grup_uyeleri where oda_id = p_oda and uye_id = p_uye;
  update oda_uyeleri set durum = 'cikarildi' where oda_id = p_oda and uye_id = p_uye;
end $$;
create function public.sustur(p_oda bigint, p_uye uuid, p_sustur boolean) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(oda_yetkim(p_oda, 'sustur'));
  perform zorunlu_hedef(p_oda, p_uye);
  update oda_uyeleri set susturuldu = p_sustur where oda_id = p_oda and uye_id = p_uye;
end $$;

-- ---------- yetki gruplari (yalnizca sef) ----------
create function public.grup_kaydet(p_oda bigint, p_id bigint, p_ad text, p_anket_ac boolean, p_anket_kapat boolean,
  p_uye_kabul boolean, p_mesaj_sil boolean, p_sustur boolean, p_cikar boolean) returns bigint
language plpgsql security definer set search_path = public as $$
declare v bigint;
begin
  perform zorunlu(sef_mi(p_oda));
  if char_length(btrim(p_ad)) not between 1 and 40 then raise exception 'Grup adı 1 ile 40 karakter arasında olmalı.'; end if;
  if p_id is null then
    if (select count(*) from oda_gruplari where oda_id = p_oda) >= 10 then raise exception 'En fazla 10 yetki grubu açılabilir.'; end if;
    insert into oda_gruplari(oda_id, ad, anket_ac, anket_kapat, uye_kabul, mesaj_sil, sustur, cikar)
    values (p_oda, btrim(p_ad), p_anket_ac, p_anket_kapat, p_uye_kabul, p_mesaj_sil, p_sustur, p_cikar) returning id into v;
  else
    update oda_gruplari set ad = btrim(p_ad), anket_ac = p_anket_ac, anket_kapat = p_anket_kapat, uye_kabul = p_uye_kabul,
      mesaj_sil = p_mesaj_sil, sustur = p_sustur, cikar = p_cikar where id = p_id and oda_id = p_oda returning id into v;
  end if;
  return v;
exception when unique_violation then raise exception 'Bu adda bir grup zaten var.';
end $$;
create function public.grup_sil(p_oda bigint, p_id bigint) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(sef_mi(p_oda)); delete from oda_gruplari where id = p_id and oda_id = p_oda; end $$;
create function public.grup_uyeligi(p_oda bigint, p_grup bigint, p_uye uuid, p_uyede boolean) returns void
language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(sef_mi(p_oda));
  if p_uyede then
    if not exists (select 1 from oda_gruplari where id = p_grup and oda_id = p_oda)
       or not exists (select 1 from oda_uyeleri where oda_id = p_oda and uye_id = p_uye and durum = 'uye') then
      raise exception 'Yetki yalnızca oda üyesine verilebilir.'; end if;
    insert into oda_grup_uyeleri values (p_grup, p_oda, p_uye) on conflict do nothing;
  else delete from oda_grup_uyeleri where grup_id = p_grup and oda_id = p_oda and uye_id = p_uye; end if;
end $$;

-- ---------- anket ve sohbet ----------
create function public.anket_ac(p_oda bigint, p_soru text, p_secenekler text[]) returns bigint
language plpgsql security definer set search_path = public as $$
declare temiz text[]; v bigint;
begin
  perform zorunlu(oda_yetkim(p_oda, 'anket_ac'));
  temiz := array(select btrim(s, E' \t\r\n') from unnest(p_secenekler) with ordinality t(s, n) where btrim(s, E' \t\r\n') <> '' order by n);
  if cardinality(temiz) not between 2 and 4 or cardinality(temiz) <> (select count(distinct s) from unnest(temiz) s)
     or exists (select 1 from unnest(temiz) s where char_length(s) > 80) then raise exception '2 ile 4 arasında farklı seçenek yaz.'; end if;
  if char_length(btrim(p_soru)) not between 1 and 200 then raise exception 'Soru 1 ile 200 karakter arasında olmalı.'; end if;
  insert into anketler(oda_id, soru, secenekler, acan) values (p_oda, btrim(p_soru), temiz, auth.uid()) returning id into v;
  return v;
exception when unique_violation then raise exception 'Önce açık anketi kapat.';
end $$;
create function public.anket_kapat(p_oda bigint, p_id bigint) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(oda_yetkim(p_oda, 'anket_kapat')); update anketler set acik = false where id = p_id and oda_id = p_oda; end $$;
create function public.oy_ver(p_anket bigint, p_secim int) returns void language plpgsql security definer set search_path = public as $$
declare a anketler;
begin
  select * into a from anketler where id = p_anket for share;
  perform zorunlu(uyede_mi(a.oda_id));
  if not a.acik then raise exception 'Bu anket kapalı.'; end if;
  if p_secim is null or p_secim < 0 or p_secim >= cardinality(a.secenekler) then raise exception 'Geçersiz seçim.'; end if;
  insert into oylar values (p_anket, auth.uid(), p_secim);
exception when unique_violation then raise exception 'Bu ankette zaten oy verdin.';
end $$;
create function public.mesaj_yaz(p_oda bigint, p_metin text) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(uyede_mi(p_oda));
  if exists (select 1 from oda_uyeleri where oda_id = p_oda and uye_id = auth.uid() and susturuldu) then raise exception 'Bu odada susturuldun.'; end if;
  if char_length(btrim(p_metin)) not between 1 and 500 then raise exception 'Mesaj 1 ile 500 karakter arasında olmalı.'; end if;
  perform pg_advisory_xact_lock(hashtext('mesaj' || auth.uid()::text));
  if (select count(*) from mesajlar where uye_id = auth.uid() and zaman > now() - interval '10 seconds') >= 3 then raise exception 'Çok hızlı yazıyorsun.'; end if;
  insert into mesajlar(oda_id, uye_id, metin) values (p_oda, auth.uid(), btrim(p_metin));
end $$;
create function public.mesaj_sil(p_mesaj bigint) returns void language plpgsql security definer set search_path = public as $$
declare m mesajlar;
begin
  select * into m from mesajlar where id = p_mesaj;
  perform zorunlu(oda_yetkim(m.oda_id, 'mesaj_sil'));
  if m.uye_id <> auth.uid() then perform zorunlu_hedef(m.oda_id, m.uye_id); end if;
  update mesajlar set silindi = true where id = p_mesaj;
end $$;
create function public.sikayet_et(p_oda bigint, p_mesaj bigint, p_neden text) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(aktif() and oda(p_oda) is not null);
  if char_length(btrim(p_neden)) not between 3 and 300 then raise exception 'Nedeni 3 ile 300 karakter arasında yaz.'; end if;
  if (select count(*) from sikayetler where eden = auth.uid() and zaman > now() - interval '1 hour') >= 5 then raise exception 'Çok fazla şikâyet gönderdin.'; end if;
  insert into sikayetler(oda_id, eden, mesaj_id, neden)
  values (p_oda, auth.uid(), (select id from mesajlar where id = p_mesaj and oda_id = p_oda and uyede_mi(p_oda)), btrim(p_neden));
end $$;

-- ---------- site admini ----------
create function public.site_kaydet(p_karsilama text, p_duyuru text, p_kurallar text) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(admin_mi());
  update site_ayari set karsilama = left(btrim(p_karsilama),300), duyuru = left(btrim(p_duyuru),500), kurallar = left(btrim(p_kurallar),3000) where tek;
end $$;
create function public.sikayet_listesi() returns table(id bigint, oda_id bigint, oda_adi text, eden text, neden text, mesaj text, yazan_id uuid, yazan text, sef_id uuid, sef text)
language plpgsql stable security definer set search_path = public as $$
#variable_conflict use_column
begin
  perform zorunlu(admin_mi());
  return query select s.id, o.id, o.ad, e.kullanici, s.neden, m.metin, y.id, y.kullanici, f.id, f.kullanici
    from sikayetler s join odalar o on o.id = s.oda_id join profiller f on f.id = o.sef
    left join profiller e on e.id = s.eden left join mesajlar m on m.id = s.mesaj_id left join profiller y on y.id = m.uye_id
    where not s.cozuldu order by s.id limit 100;
end $$;
create function public.sikayet_coz(p_id bigint) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(admin_mi()); update sikayetler set cozuldu = true where id = p_id; end $$;
create function public.oda_kapat(p_oda bigint) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(admin_mi()); update odalar set kapatildi = true where id = p_oda; end $$;
create function public.engelle(p_uye uuid, p_engelli boolean) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(admin_mi()); update profiller set engelli = p_engelli where id = p_uye and not admin; end $$;
create function public.kullanicilar() returns table(id uuid, kullanici text, engelli boolean) language plpgsql stable security definer set search_path = public as $$
#variable_conflict use_column
begin
  perform zorunlu(admin_mi());
  return query select p.id, p.kullanici, p.engelli from profiller p where not p.admin order by p.kayit desc limit 200;
end $$;
