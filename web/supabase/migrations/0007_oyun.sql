-- Oyunun kendisi: üyeler iş yapar, gelişim çubuğu dolunca yıl kendiliğinden kapanır.
alter table public.odalar
  add column n0 int, add column yil int not null default 1, add column ilerleme int not null default 0,
  add column yiyecek numeric not null default 0, add column ates numeric not null default 0, add column barinak numeric not null default 0,
  add column moral numeric not null default 70, add column kesif numeric not null default 0, add column suru numeric not null default 1,
  add column sifa int not null default 0, add column kesifler text[] not null default '{}', add column rapor text[] not null default '{}';
alter table public.oda_uyeleri add column ata boolean not null default false;
alter table public.mesajlar alter column uye_id drop not null;  -- null = sistem mesajı
create table public.hareketler (
  oda_id bigint references public.odalar on delete cascade,
  uye_id uuid references public.profiller on delete cascade,
  zaman timestamptz not null default now()
);
create index on public.hareketler (oda_id, uye_id, zaman);
alter table public.hareketler enable row level security;

create function public.oyun_hedefi(p_oda bigint) returns int language sql stable security definer set search_path = public as $$
  select greatest(4 * count(*)::int, 4) from oda_uyeleri where oda_id = p_oda and durum = 'uye' and not ata;
$$;
create function public.kesif_bedeli(p_kesif text, p_n int) returns int language sql immutable as $$
  select greatest(2, ceil(p_n * case p_kesif when 'mizrak' then 1.5 when 'ot' then 1.5 when 'comlek' then 2
    when 'evcil' then 3 when 'tarim' then 3.5 when 'kerpic' then 2.5 end))::int;
$$;
create function public.oyun_kur(p_oda bigint) returns void language plpgsql security definer set search_path = public as $$
declare n int;
begin
  select count(*) into n from oda_uyeleri where oda_id = p_oda and durum = 'uye';
  update odalar set n0 = n, yiyecek = n * 6, barinak = ceil(n * 1.07) + 1, kesif = 0 where id = p_oda;
end $$;
revoke all on function public.oyun_kur(bigint) from public, anon, authenticated;
create or replace function public.oyunu_baslat(p_oda bigint) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(sef_mi(p_oda));
  update odalar set basladi_at = now() where id = p_oda and basladi_at is null;
  if not found then raise exception 'Oyun zaten başladı.'; end if;
  perform oyun_kur(p_oda);
end $$;
select public.oyun_kur(id) from public.odalar where basladi_at is not null;

create function public.yil_kapat(p_oda bigint) returns void language plpgsql security definer set search_path = public as $$
declare o odalar; kisi int; donen int; d numeric := 0; olen int; ihtiyac numeric; er numeric; dm numeric := 0; hasta numeric;
  r text[] := '{}'; aclik boolean := false; sef_id uuid;
begin
  select * into o from odalar where id = p_oda;
  select count(*) into kisi from oda_uyeleri where oda_id = p_oda and durum = 'uye' and not ata;
  if o.yil = 3 and random() < 0.6 then r := r || 'Sert kış bastırdı; ateş ihtiyacı arttı.'::text; ihtiyac := kisi * 3.2; else ihtiyac := kisi * 2; end if;
  if o.yil = 6 and random() < 0.4 then r := r || 'Kuraklık! Ambarın dörtte biri bozuldu.'::text; o.yiyecek := o.yiyecek * 0.75; end if;
  hasta := 0.015;
  if o.yil = 8 and random() < 0.25 then r := r || 'Salgın kampı sardı.'::text; hasta := hasta + 0.09; end if;

  o.yiyecek := o.yiyecek - kisi * 6;
  if o.yiyecek < 0 then aclik := true; d := d + (-o.yiyecek / 6) * 0.4; o.yiyecek := 0; r := r || 'Açlık: yiyecek yetmedi.'::text; end if;
  if not ('comlek' = any(o.kesifler)) and o.yiyecek > 0 then o.yiyecek := o.yiyecek * 0.6; r := r || 'Çömlek olmadığı için stoğun bir kısmı bozuldu.'::text; end if;
  er := least(1, o.ates / greatest(ihtiyac, 1));
  if er < 0.9 then r := r || 'Ateş yetmedi, soğuk vurdu.'::text; end if;
  d := d + kisi * (1 - er) * 0.06 + kisi * hasta * (1 - least(0.85, o.sifa::numeric / greatest(kisi,1) * (case when 'ot' = any(o.kesifler) then 0.75 else 0.5 end) * 2));

  -- geçen yılın ata ruhları döner, sonra bu yılın kayıpları seçilir (şef ölmez, en az bir kişi kalır)
  update oda_uyeleri set ata = false where oda_id = p_oda and ata;
  get diagnostics donen = row_count;
  olen := floor(d) + (case when random() < d - floor(d) then 1 else 0 end);
  select sef into sef_id from odalar where id = p_oda;
  update oda_uyeleri set ata = true where (oda_id, uye_id) in (
    select oda_id, uye_id from oda_uyeleri where oda_id = p_oda and durum = 'uye' and uye_id <> sef_id order by random() limit olen);
  get diagnostics olen = row_count;

  if aclik then dm := dm - 12; elsif o.yiyecek > kisi * 2 then dm := dm + 3; else dm := dm - 1; end if;
  if kisi > o.barinak then dm := dm - (kisi / greatest(o.barinak,1) - 1) * 40; r := r || 'Barınak yetmiyor, insanlar açıkta uyuyor.'::text; end if;
  dm := dm + (case when er >= 0.95 then 2 else -6 end) - olen * 0.4;
  o.moral := greatest(0, least(100, o.moral + dm));
  o.suru := least(1, o.suru + 0.08 + (case when 'evcil' = any(o.kesifler) then 0.1 else 0 end));
  if o.moral < 35 then r := r || 'Huzursuzluk var: gelecek yıl verim düşecek.'::text; end if;
  r := array[format('%s. yıl bitti: %s kayıp, %s ata ruhu geri döndü.', o.yil, olen, donen)] || r;

  update odalar set yil = o.yil + 1, ilerleme = 0, ates = 0, sifa = 0, yiyecek = o.yiyecek, moral = o.moral, suru = o.suru, rapor = r where id = p_oda;
  insert into mesajlar(oda_id, uye_id, metin) values (p_oda, null, left(array_to_string(r, ' '), 500));
end $$;
revoke all on function public.yil_kapat(bigint) from public, anon, authenticated;

create function public.is_yap(p_oda bigint, p_is text) returns void language plpgsql security definer set search_path = public as $$
declare o odalar; verim numeric;
begin
  perform zorunlu(uyede_mi(p_oda));
  select * into o from odalar where id = p_oda for update;  -- aynı anda gelen işler sıraya girer
  if o.basladi_at is null then raise exception 'Oyun henüz başlamadı.'; end if;
  if p_is is null or p_is not in ('avla','topla','odun','barinak','alet','sifa') then raise exception 'Böyle bir iş yok.'; end if;
  if (select ata from oda_uyeleri where oda_id = p_oda and uye_id = auth.uid()) then
    raise exception 'Bu yıl ata ruhusun; gelecek yıl döneceksin.'; end if;
  delete from hareketler where oda_id = p_oda and uye_id = auth.uid() and zaman < now() - interval '24 hours';
  if (select count(*) from hareketler where oda_id = p_oda and uye_id = auth.uid()) >= 5 then
    raise exception 'Bugünlük yoruldun. Yarın yine çalışabilirsin.'; end if;
  insert into hareketler(oda_id, uye_id) values (p_oda, auth.uid());
  verim := case when o.moral < 35 then 0.85 else 1 end;
  if p_is = 'avla' then
    o.yiyecek := o.yiyecek + 5 * o.suru * verim * (case when 'mizrak' = any(o.kesifler) then 1.3 else 1 end);
    o.suru := greatest(0.15, o.suru - 0.4 / greatest(oyun_hedefi(p_oda), 1));
  elsif p_is = 'topla' then o.yiyecek := o.yiyecek + verim * (case when 'tarim' = any(o.kesifler) then 6 else 3.5 end);
  elsif p_is = 'odun' then o.ates := o.ates + 5 * verim;
  elsif p_is = 'barinak' then o.barinak := o.barinak + verim * (case when 'kerpic' = any(o.kesifler) then 1.5 else 1 end);
  elsif p_is = 'alet' then o.kesif := o.kesif + 2 * verim;
  else o.sifa := o.sifa + 1;
  end if;
  update odalar set yiyecek = o.yiyecek, suru = o.suru, ates = o.ates, barinak = o.barinak, kesif = o.kesif, sifa = o.sifa,
    ilerleme = ilerleme + 1 where id = p_oda returning * into o;
  if o.ilerleme >= oyun_hedefi(p_oda) then perform yil_kapat(p_oda); end if;
end $$;

create function public.kesfet(p_oda bigint, p_kesif text) returns void language plpgsql security definer set search_path = public as $$
declare o odalar; bedel int; kosul text; ad text;
begin
  perform zorunlu(oda_yetkim(p_oda, 'anket_ac'));
  select * into o from odalar where id = p_oda for update;
  ad := case p_kesif when 'mizrak' then 'Taş uçlu mızrak' when 'ot' then 'Şifalı otlar' when 'comlek' then 'Çömlek'
    when 'evcil' then 'Hayvan evcilleştirme' when 'tarim' then 'Tarım' when 'kerpic' then 'Kerpiç ev' end;
  if ad is null or o.basladi_at is null or p_kesif = any(o.kesifler) then raise exception 'Bu keşif şimdi yapılamaz.'; end if;
  kosul := case p_kesif when 'evcil' then 'mizrak' when 'tarim' then 'comlek' when 'kerpic' then 'tarim' end;
  if kosul is not null and not (kosul = any(o.kesifler)) then raise exception 'Önce ön koşulu keşfet.'; end if;
  bedel := kesif_bedeli(p_kesif, o.n0);
  if o.kesif < bedel then raise exception 'Keşif puanı yetmiyor.'; end if;
  update odalar set kesif = kesif - bedel, kesifler = kesifler || p_kesif where id = p_oda;
  insert into mesajlar(oda_id, uye_id, metin) values (p_oda, null, 'Keşif: ' || ad);
end $$;

-- ata ruhları oy veremez
create or replace function public.oy_ver(p_anket bigint, p_secim int) returns void language plpgsql security definer set search_path = public as $$
declare a anketler;
begin
  select * into a from anketler where id = p_anket for share;
  perform zorunlu(uyede_mi(a.oda_id));
  if (select ata from oda_uyeleri where oda_id = a.oda_id and uye_id = auth.uid()) then raise exception 'Ata ruhları oy veremez.'; end if;
  if not a.acik then raise exception 'Bu anket kapalı.'; end if;
  if p_secim is null or p_secim < 0 or p_secim >= cardinality(a.secenekler) then raise exception 'Geçersiz seçim.'; end if;
  insert into oylar values (p_anket, auth.uid(), p_secim);
exception when unique_violation then raise exception 'Bu ankette zaten oy verdin.';
end $$;

-- oda(): eski görünüm korunur, üstüne oyun durumu ve sistem mesajları eklenir
alter function public.oda(bigint) rename to oda_temel;
revoke all on function public.oda_temel(bigint) from public, anon, authenticated;
create function public.oda(p_oda bigint) returns jsonb language plpgsql stable security definer set search_path = public as $$
declare r jsonb := oda_temel(p_oda); o odalar; kisi int;
begin
  if r is null or not uyede_mi(p_oda) then return r; end if;
  select * into o from odalar where id = p_oda;
  r := r || jsonb_build_object('mesajlar', (select coalesce(jsonb_agg(x.j order by x.id), '[]') from (
    select m.id, jsonb_build_object('id', m.id, 'ad', p.kullanici, 'metin', case when m.silindi then null else m.metin end, 'zaman', m.zaman) j
    from mesajlar m left join profiller p on p.id = m.uye_id where m.oda_id = p_oda order by m.id desc limit 50) x));
  if o.basladi_at is null then return r; end if;
  select count(*) into kisi from oda_uyeleri where oda_id = p_oda and durum = 'uye' and not ata;
  return r || jsonb_build_object('oyun', jsonb_build_object(
    'yil', o.yil, 'ilerleme', o.ilerleme, 'hedef', oyun_hedefi(p_oda), 'kisi', kisi,
    'yiyecek', round(o.yiyecek, 1), 'ihtiyac', kisi * 6, 'ates', round(o.ates, 1), 'ates_ihtiyac', kisi * 2,
    'barinak', floor(o.barinak), 'moral', round(o.moral), 'kesif', floor(o.kesif), 'suru', round(o.suru * 100),
    'kesifler', o.kesifler, 'rapor', o.rapor,
    'bedeller', (select jsonb_object_agg(k, kesif_bedeli(k, o.n0)) from unnest(array['mizrak','ot','comlek','evcil','tarim','kerpic']) k),
    'ata', (select ata from oda_uyeleri where oda_id = p_oda and uye_id = auth.uid()),
    'hak', greatest(0, 5 - (select count(*) from hareketler where oda_id = p_oda and uye_id = auth.uid() and zaman >= now() - interval '24 hours'))));
end $$;
