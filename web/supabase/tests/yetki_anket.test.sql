begin;
create extension if not exists pgtap with schema extensions;
set search_path = public, extensions;
select plan(19);

create function pg_temp.kisi(n int, ad text, adm boolean, onay boolean) returns void language sql as $$
  insert into auth.users(id, email) values (('00000000-0000-0000-0000-00000000000' || n)::uuid, ad || '@t.invalid');
  insert into public.profiller(id, kullanici, admin, onayli) values (('00000000-0000-0000-0000-00000000000' || n)::uuid, ad, adm, onay);
$$;
create function pg_temp.ol(n int, aal text default 'aal1') returns void language sql as $$
  select set_config('request.jwt.claims', json_build_object('sub','00000000-0000-0000-0000-00000000000' || n,'role','authenticated','aal',aal)::text, true);
$$;
delete from oylar; delete from anketler; update oyun set basladi_at = null;
select pg_temp.kisi(1,'pg_admin',true,true);
select pg_temp.kisi(2,'pg_yetkili',false,true);
select pg_temp.kisi(3,'pg_uye',false,true);
select pg_temp.kisi(4,'pg_yeni',false,false);

select pg_temp.ol(1,'aal1');
select throws_ok($$select grup_kaydet(null,'g',true,true,true)$$,'P0001','Bu işlem için yetkin yok.','aal1 admin grup açamaz');
select pg_temp.ol(1,'aal2');
select lives_ok($$select grup_kaydet(null,'pg_grup',false,false,true)$$,'aal2 admin grup açar');
select grup_uyeligi((select id from yetki_gruplari where ad='pg_grup'),'00000000-0000-0000-0000-000000000002',true);

select pg_temp.ol(3);
select throws_ok($$select uye_onayla('00000000-0000-0000-0000-000000000004')$$,'P0001','Bu işlem için yetkin yok.','yetkisiz üye onaylayamaz');
select throws_ok($$select anket_ac('s', array['a','b'])$$,'P0001','Bu işlem için yetkin yok.','yetkisiz anket açamaz');
select pg_temp.ol(2);
select throws_ok($$select grup_kaydet(null,'h',true,true,true)$$,'P0001','Bu işlem için yetkin yok.','yetkili grup açamaz');
select throws_ok($$select oyunu_baslat()$$,'P0001','Bu işlem için yetkin yok.','yetkili oyunu başlatamaz');
select uye_reddet('00000000-0000-0000-0000-000000000003');
select is((select count(*)::int from profiller where kullanici='pg_uye'),1,'onaylı hesap silinmez');

select pg_temp.ol(1,'aal2');
select throws_ok($$select anket_ac('s', array['a'])$$,'P0001','2 ile 4 arasında farklı seçenek yaz.','tek seçenek reddedilir');
select throws_ok($$select anket_ac('s', array['a','b','c','d','e'])$$,'P0001','2 ile 4 arasında farklı seçenek yaz.','beş seçenek reddedilir');
select anket_ac('soru', array['a','b']);
select throws_ok($$select anket_ac('soru2', array['a','b'])$$,'P0001','Önce açık anketi kapat.','tek açık anket');

select pg_temp.ol(4);
select throws_ok($$select oy_ver((select max(id) from anketler),0)$$,'P0001','Oy vermek için onaylı üye olmalısın.','onaysız oy veremez');
select pg_temp.ol(3);
select is((select sonuclar from anket_listesi() where acik), null::int[], 'oy vermeden sonuç görünmez');
select throws_ok($$select oy_ver((select max(id) from anketler),2)$$,'P0001','Geçersiz seçim.','aralık dışı');
select oy_ver((select max(id) from anketler),0);
select throws_ok($$select oy_ver((select max(id) from anketler),1)$$,'P0001','Bu ankette zaten oy verdin.','ikinci oy yok');
select is((select sonuclar from anket_listesi() where acik), array[1,0], 'oy verince sonuç görünür, ilk oy değişmedi');

select pg_temp.ol(1,'aal2');
select anket_kapat((select max(id) from anketler));
select pg_temp.ol(2);
select throws_ok($$select oy_ver((select max(id) from anketler),0)$$,'P0001','Bu anket kapalı.','kapalı ankete oy yok');

select pg_temp.ol(1,'aal2');
select grup_uyeligi((select id from yetki_gruplari where ad='pg_grup'),'00000000-0000-0000-0000-000000000002',false);
select pg_temp.ol(2);
select throws_ok($$select uye_onayla('00000000-0000-0000-0000-000000000004')$$,'P0001','Bu işlem için yetkin yok.','yetki geri alınınca hemen reddedilir');

select pg_temp.ol(1,'aal2');
select oyunu_baslat();
select throws_ok($$select oyunu_baslat()$$,'P0001','Oyun zaten başladı.','ikinci başlatma yok');
select uye_reddet('00000000-0000-0000-0000-000000000004');
select is((select count(*)::int from auth.users where id='00000000-0000-0000-0000-000000000004'),0,'reddedilen onaysız hesap silinir, ad boşalır');
select * from finish();
rollback;
