create table public.profiller (
  id uuid primary key references auth.users on delete cascade,
  kullanici text not null unique,
  onayli boolean not null default false,
  admin boolean not null default false,
  dm_kodu text not null default 'ATES-' || lpad(floor(random()*10000)::int::text, 4, '0'),
  kayit timestamptz not null default now()
);
create table public.hiz (anahtar text not null, zaman timestamptz not null default now());
create index on public.hiz (anahtar, zaman);
alter table public.profiller enable row level security;
alter table public.hiz enable row level security;
grant all on public.profiller, public.hiz to service_role;

create function public.hiz_siniri(p_anahtar text, p_limit int, p_saniye int) returns boolean
language plpgsql security definer set search_path = public as $$
begin
  perform pg_advisory_xact_lock(hashtext(p_anahtar));
  delete from hiz where anahtar = p_anahtar and zaman < now() - make_interval(secs => p_saniye);
  if (select count(*) from hiz where anahtar = p_anahtar) >= p_limit then return false; end if;
  insert into hiz(anahtar) values (p_anahtar);
  return true;
end $$;
revoke all on function public.hiz_siniri(text,int,int) from public, anon, authenticated;
grant execute on function public.hiz_siniri(text,int,int) to service_role;
