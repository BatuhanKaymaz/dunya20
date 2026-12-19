create table public.anketler (
  id bigint generated always as identity primary key,
  soru text not null check (char_length(soru) between 1 and 200),
  secenekler text[] not null,
  acik boolean not null default true,
  acilis timestamptz not null default now(),
  kapanis timestamptz,
  acan uuid references public.profiller on delete set null
);
create unique index tek_acik_anket on public.anketler (acik) where acik;
create table public.oylar (
  anket_id bigint references public.anketler on delete cascade,
  uye_id uuid references public.profiller on delete cascade,
  secim int not null,
  primary key (anket_id, uye_id)
);
create table public.oyun (tek boolean primary key default true check (tek), basladi_at timestamptz);
insert into public.oyun default values;
alter table public.anketler enable row level security;
alter table public.oylar enable row level security;
alter table public.oyun enable row level security;

create function public.anket_listesi() returns table(id bigint, soru text, secenekler text[], acik boolean, benim_secim int, sonuclar int[])
language sql stable security definer set search_path = public as $$
  select a.id, a.soru, a.secenekler, a.acik, o.secim,
    case when not a.acik or o.secim is not null then
      array(select (select count(*)::int from oylar x where x.anket_id = a.id and x.secim = i - 1)
            from generate_subscripts(a.secenekler, 1) i order by i)
    end
  from anketler a left join oylar o on o.anket_id = a.id and o.uye_id = auth.uid()
  order by a.acik desc, a.id desc limit 20;
$$;
create function public.anket_ac(p_soru text, p_secenekler text[]) returns bigint language plpgsql security definer set search_path = public as $$
declare temiz text[]; v bigint;
begin
  perform zorunlu(yetkim_var('anket_ac'));
  temiz := array(select btrim(s, E' \t\r\n') from unnest(p_secenekler) with ordinality t(s, n) where btrim(s, E' \t\r\n') <> '' order by n);
  if cardinality(temiz) not between 2 and 4 or cardinality(temiz) <> (select count(distinct s) from unnest(temiz) s)
     or exists (select 1 from unnest(temiz) s where char_length(s) > 80) then
    raise exception '2 ile 4 arasında farklı seçenek yaz.';
  end if;
  if char_length(btrim(p_soru)) not between 1 and 200 then raise exception 'Soru 1 ile 200 karakter arasında olmalı.'; end if;
  insert into anketler(soru, secenekler, acan) values (btrim(p_soru), temiz, auth.uid()) returning id into v;
  return v;
exception when unique_violation then raise exception 'Önce açık anketi kapat.';
end $$;
create function public.anket_kapat(p_id bigint) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(yetkim_var('anket_kapat')); update anketler set acik = false, kapanis = now() where id = p_id and acik; end $$;
create function public.anket_sil(p_id bigint) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(admin_mi()); delete from anketler where id = p_id; end $$;
create function public.oy_ver(p_anket bigint, p_secim int) returns void language plpgsql security definer set search_path = public as $$
declare a anketler;
begin
  if not exists (select 1 from profiller where id = auth.uid() and onayli) then
    raise exception 'Oy vermek için onaylı üye olmalısın.'; end if;
  select * into a from anketler where id = p_anket for share;
  if a.id is null or not a.acik then raise exception 'Bu anket kapalı.'; end if;
  if p_secim is null or p_secim < 0 or p_secim >= cardinality(a.secenekler) then raise exception 'Geçersiz seçim.'; end if;
  insert into oylar values (p_anket, auth.uid(), p_secim);
exception when unique_violation then raise exception 'Bu ankette zaten oy verdin.';
end $$;
create function public.durum() returns table(basladi boolean, uye_sayisi int) language sql stable security definer set search_path = public as $$
  select (select basladi_at is not null from oyun), (select count(*)::int from profiller where onayli and not admin);
$$;
create function public.oyunu_baslat() returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(admin_mi());
  update oyun set basladi_at = now() where basladi_at is null;
  if not found then raise exception 'Oyun zaten başladı.'; end if;
end $$;
