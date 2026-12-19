-- İki adımlı doğrulama kaldırıldı: admin yetkisi yalnızca profil bayrağına bakar.
create or replace function public.admin_mi() returns boolean language sql stable security definer set search_path = public as $$
  select coalesce((select admin from profiller where id = auth.uid()), false);
$$;
delete from auth.mfa_factors where user_id in (select id from public.profiller where admin);
