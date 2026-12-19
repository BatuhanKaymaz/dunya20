create function public.oturumlari_kapat(p_uye uuid) returns void language sql security definer set search_path = public as $$
  delete from auth.sessions where user_id = p_uye;
$$;
revoke all on function public.oturumlari_kapat(uuid) from public, anon, authenticated;
grant execute on function public.oturumlari_kapat(uuid) to service_role;
