begin;
create extension if not exists pgtap with schema extensions;
set search_path = public, extensions;
select plan(16);

create function pg_temp.id(n int) returns uuid language sql as $$ select ('00000000-0000-0000-0000-' || lpad(n::text,12,'0'))::uuid $$;
create function pg_temp.kisi(n int, ad text) returns void language sql as $$
  insert into auth.users(id,email) values (pg_temp.id(n), ad||'@t.invalid');
  insert into public.profiller(id,kullanici) values (pg_temp.id(n), ad);
$$;
create function pg_temp.ol(n int) returns void language sql as $$
  select set_config('request.jwt.claims', json_build_object('sub',pg_temp.id(n),'role','authenticated')::text, true);
$$;
select pg_temp.kisi(11,'pg_o_sef'), pg_temp.kisi(12,'pg_o_uye'), pg_temp.kisi(13,'pg_o_dis');
create temp table t(a bigint);
select pg_temp.ol(11);
insert into t select oda_kur('Oyun denemesi',false,false);
select pg_temp.ol(12); select oda_katil((select a from t));

select throws_ok($$select is_yap((select a from t),'avla')$$,'P0001','Oyun henüz başlamadı.','başlamadan iş yapılmaz');
select pg_temp.ol(11); select oyunu_baslat((select a from t));
select is((select (oda((select a from t))->'oyun'->>'yiyecek')::numeric), 12::numeric, 'kişi başı 6 yiyecekle başlar');
select is((select (oda((select a from t))->'oyun'->>'hedef')::int), 8, 'hedef kişi başı 4 iş');
select pg_temp.ol(13);
select throws_ok($$select is_yap((select a from t),'avla')$$,'P0001','Bu işlem için yetkin yok.','yabancı iş yapamaz');
select pg_temp.ol(11);
select throws_ok($$select is_yap((select a from t),'uyu')$$,'P0001','Böyle bir iş yok.','bilinmeyen iş');
select is_yap((select a from t),'avla');
select is((select (oda((select a from t))->'oyun'->>'yiyecek')::numeric), 17::numeric, 'av yiyecek getirir');
select is((select (oda((select a from t))->'oyun'->>'ilerleme')::int), 1, 'iş çubuğu doldurur');
select is_yap((select a from t),'topla'), is_yap((select a from t),'odun'), is_yap((select a from t),'barinak'), is_yap((select a from t),'alet');
select throws_ok($$select is_yap((select a from t),'avla')$$,'P0001','Bugünlük yoruldun. Yarın yine çalışabilirsin.','günde 5 iş');
select throws_ok($$select kesfet((select a from t),'mizrak')$$,'P0001','Keşif puanı yetmiyor.','puansız keşif yok');
select pg_temp.ol(12);
select throws_ok($$select kesfet((select a from t),'mizrak')$$,'P0001','Bu işlem için yetkin yok.','yetkisiz keşif seçemez');
select is_yap((select a from t),'alet'), is_yap((select a from t),'odun'), is_yap((select a from t),'sifa');
select is((select (oda((select a from t))->'oyun'->>'yil')::int), 2, 'çubuk dolunca yıl kendiliğinden biter');
select is((select (oda((select a from t))->'oyun'->>'ilerleme')::int), 0, 'çubuk sıfırlanır');
select ok((select count(*) from mesajlar where oda_id=(select a from t) and uye_id is null) = 1, 'yıl raporu sohbete düşer');
update oda_uyeleri set ata = true where oda_id=(select a from t) and uye_id=pg_temp.id(12);
select throws_ok($$select is_yap((select a from t),'avla')$$,'P0001','Bu yıl ata ruhusun; gelecek yıl döneceksin.','ata ruhu çalışamaz');
select pg_temp.ol(11);
update odalar set kesif = 100 where id=(select a from t);
select throws_ok($$select kesfet((select a from t),'tarim')$$,'P0001','Önce ön koşulu keşfet.','ön koşul');
select lives_ok($$select kesfet((select a from t),'mizrak')$$,'şef keşif yapar');
select * from finish();
rollback;
