create table public.yetki_gruplari (
  id bigint generated always as identity primary key,
  ad text not null unique check (char_length(ad) between 1 and 40),
  anket_ac boolean not null default false,
  anket_kapat boolean not null default false,
  uye_onayla boolean not null default false
);
create table public.grup_uyeleri (
  grup_id bigint references public.yetki_gruplari on delete cascade,
  uye_id uuid references public.profiller on delete cascade,
  primary key (grup_id, uye_id)
);
alter table public.yetki_gruplari enable row level security;
alter table public.grup_uyeleri enable row level security;

create function public.admin_mi() returns boolean language sql stable security definer set search_path = public as $$
  select coalesce((select admin from profiller where id = auth.uid()), false) and coalesce(auth.jwt()->>'aal','') = 'aal2';
$$;
create function public.yetkim_var(p_yetki text) returns boolean language sql stable security definer set search_path = public as $$
  select admin_mi() or exists (
    select 1 from grup_uyeleri u join yetki_gruplari g on g.id = u.grup_id join profiller p on p.id = u.uye_id
    where u.uye_id = auth.uid() and p.onayli and not p.admin
      and case p_yetki when 'anket_ac' then g.anket_ac when 'anket_kapat' then g.anket_kapat when 'uye_onayla' then g.uye_onayla else false end);
$$;
create function public.zorunlu(p boolean) returns void language plpgsql as $$
begin if not coalesce(p,false) then raise exception 'Bu işlem için yetkin yok.'; end if; end $$;

create function public.ben() returns table(kullanici text, onayli boolean, admin boolean, yetkiler text[], dm_kodu text)
language sql stable security definer set search_path = public as $$
  select p.kullanici, p.onayli, p.admin,
    array(select y from unnest(array['anket_ac','anket_kapat','uye_onayla']) y where yetkim_var(y)),
    case when p.onayli then null else p.dm_kodu end
  from profiller p where p.id = auth.uid();
$$;
create function public.bekleyen_uyeler() returns table(id uuid, kullanici text, dm_kodu text, kayit timestamptz)
language plpgsql stable security definer set search_path = public as $$
#variable_conflict use_column
begin
  perform zorunlu(yetkim_var('uye_onayla'));
  return query select p.id, p.kullanici, p.dm_kodu, p.kayit from profiller p where not p.onayli order by p.kayit limit 200;
end $$;
create function public.uye_onayla(p_uye uuid) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(yetkim_var('uye_onayla')); update profiller set onayli = true where id = p_uye; end $$;
create function public.uye_reddet(p_uye uuid) returns void language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(yetkim_var('uye_onayla'));
  delete from auth.users where id = p_uye and exists (select 1 from profiller p where p.id = p_uye and not p.onayli and not p.admin);
end $$;
create function public.uyeler() returns table(id uuid, kullanici text, onayli boolean)
language plpgsql stable security definer set search_path = public as $$
#variable_conflict use_column
begin
  perform zorunlu(admin_mi());
  return query select p.id, p.kullanici, p.onayli from profiller p where not p.admin order by p.kullanici;
end $$;
create function public.gruplar() returns table(id bigint, ad text, anket_ac boolean, anket_kapat boolean, uye_onayla boolean, uyeler uuid[])
language plpgsql stable security definer set search_path = public as $$
#variable_conflict use_column
begin
  perform zorunlu(admin_mi());
  return query select g.id, g.ad, g.anket_ac, g.anket_kapat, g.uye_onayla,
    array(select u.uye_id from grup_uyeleri u where u.grup_id = g.id) from yetki_gruplari g order by g.id;
end $$;
create function public.grup_kaydet(p_id bigint, p_ad text, p_anket_ac boolean, p_anket_kapat boolean, p_uye_onayla boolean) returns bigint
language plpgsql security definer set search_path = public as $$
declare v bigint;
begin
  perform zorunlu(admin_mi());
  if p_id is null then
    insert into yetki_gruplari(ad, anket_ac, anket_kapat, uye_onayla) values (p_ad, p_anket_ac, p_anket_kapat, p_uye_onayla) returning id into v;
  else
    update yetki_gruplari set ad = p_ad, anket_ac = p_anket_ac, anket_kapat = p_anket_kapat, uye_onayla = p_uye_onayla where id = p_id returning id into v;
  end if;
  return v;
exception when unique_violation then raise exception 'Bu adda bir grup zaten var.';
end $$;
create function public.grup_sil(p_id bigint) returns void language plpgsql security definer set search_path = public as $$
begin perform zorunlu(admin_mi()); delete from yetki_gruplari where id = p_id; end $$;
create function public.grup_uyeligi(p_grup bigint, p_uye uuid, p_uyede boolean) returns void
language plpgsql security definer set search_path = public as $$
begin
  perform zorunlu(admin_mi());
  if p_uyede then insert into grup_uyeleri values (p_grup, p_uye) on conflict do nothing;
  else delete from grup_uyeleri where grup_id = p_grup and uye_id = p_uye; end if;
end $$;
