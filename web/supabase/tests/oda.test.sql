begin;
create extension if not exists pgtap with schema extensions;
set search_path = public, extensions;
select plan(26);

create function pg_temp.id(n int) returns uuid language sql as $$ select ('00000000-0000-0000-0000-' || lpad(n::text,12,'0'))::uuid $$;
create function pg_temp.kisi(n int, ad text, adm boolean default false) returns void language sql as $$
  insert into auth.users(id,email) values (pg_temp.id(n), ad||'@t.invalid');
  insert into public.profiller(id,kullanici,admin) values (pg_temp.id(n), ad, adm);
$$;
create function pg_temp.ol(n int) returns void language sql as $$
  select set_config('request.jwt.claims', json_build_object('sub',pg_temp.id(n),'role','authenticated')::text, true);
$$;
select pg_temp.kisi(1,'pg_sef'), pg_temp.kisi(2,'pg_yetkili'), pg_temp.kisi(3,'pg_uye'), pg_temp.kisi(4,'pg_baska'), pg_temp.kisi(5,'pg_admin',true);
create temp table t(a bigint, b bigint, kod text, g bigint, m bigint);
insert into t default values;

select pg_temp.ol(1);
update t set a = oda_kur('Mağara',false,false);
select is((select oda((select a from t))->>'sef_mi'),'true','kuran şef olur');
select pg_temp.ol(2); select oda_katil((select a from t));
select pg_temp.ol(3); select oda_katil((select a from t));
select pg_temp.ol(4);
update t set b = oda_kur('Gizli',true,true);
update t set kod = oda((select b from t))->>'davet_kodu';
select throws_ok($$select grup_kaydet((select a from t),null,'x',true,true,true,true,true,true)$$,'P0001','Bu işlem için yetkin yok.','başka odanın şefi karışamaz');
select throws_ok($$select oyunu_baslat((select a from t))$$,'P0001','Bu işlem için yetkin yok.','üye olmayan başlatamaz');

select pg_temp.ol(3);
select is((select oda((select b from t))), null::jsonb, 'davetli oda yabancıya görünmez');
select throws_ok($$select oda_katil((select b from t))$$,'P0001','Oda bulunamadı.','davetli odaya koda gerek');
select davetle_katil((select kod from t));
select is((select oda((select b from t))->>'durum'),'bekliyor','onaylı girişte bekler');
select throws_ok($$select mesaj_yaz((select b from t),'selam')$$,'P0001','Bu işlem için yetkin yok.','bekleyen yazamaz');
select throws_ok($$select anket_ac((select a from t),'s',array['a','b'])$$,'P0001','Bu işlem için yetkin yok.','yetkisiz anket açamaz');

select pg_temp.ol(1);
update t set g = grup_kaydet((select a from t),null,'Yardımcı',true,true,true,true,true,true);
select grup_uyeligi((select a from t),(select g from t),pg_temp.id(2),true);
select pg_temp.ol(2);
select lives_ok($$select anket_ac((select a from t),'soru',array['a','b'])$$,'yetkili anket açar');
select throws_ok($$select anket_ac((select a from t),'s2',array['a','b'])$$,'P0001','Önce açık anketi kapat.','odada tek açık anket');
select throws_ok($$select grup_uyeligi((select a from t),(select g from t),pg_temp.id(3),true)$$,'P0001','Bu işlem için yetkin yok.','yetkili yetki dağıtamaz');
select throws_ok($$select uye_cikar((select a from t),pg_temp.id(1))$$,'P0001','Bu kişiye işlem yapamazsın.','yetkili şefe dokunamaz');

select pg_temp.ol(4);
select throws_ok($$select oy_ver((select (oda_anketleri.id) from anketler oda_anketleri where oda_id=(select a from t)),0)$$,'P0001','Bu işlem için yetkin yok.','oda dışından oy yok');
select pg_temp.ol(3);
select oy_ver((select id from anketler where oda_id=(select a from t)),0);
select is((select oda((select a from t))->'anketler'->0->'sonuclar'),'[1, 0]'::jsonb,'oy verince sonuç görünür');
select throws_ok($$select oy_ver((select id from anketler where oda_id=(select a from t)),1)$$,'P0001','Bu ankette zaten oy verdin.','tek oy');
select mesaj_yaz((select a from t),'bir'), mesaj_yaz((select a from t),'iki'), mesaj_yaz((select a from t),'üç');
select throws_ok($$select mesaj_yaz((select a from t),'dört')$$,'P0001','Çok hızlı yazıyorsun.','mesaj hız sınırı');
update t set m = (select min(id) from mesajlar where oda_id = (select a from t));

select pg_temp.ol(2);
select mesaj_sil((select m from t));
select is((select oda((select a from t))->'mesajlar'->0->>'metin'), null, 'silinen mesajın metni dönmez');
select sustur((select a from t),pg_temp.id(3),true);
select pg_temp.ol(3);
select throws_ok($$select mesaj_yaz((select a from t),'x')$$,'P0001','Bu odada susturuldun.','susturulan yazamaz');
select pg_temp.ol(2);
select uye_cikar((select a from t),pg_temp.id(3));
select pg_temp.ol(3);
select throws_ok($$select oda_katil((select a from t))$$,'P0001','Bu odadan çıkarıldın.','çıkarılan geri giremez');

select pg_temp.ol(1);
select throws_ok($$select oda_ayril((select a from t))$$,'P0001','Önce şefliği devret ya da odayı sil.','şef ayrılamaz');
select oda_kur('İki',false,false), oda_kur('Üçüncü',false,false);
select throws_ok($$select oda_kur('Dört',false,false)$$,'P0001','En fazla 3 oda kurabilirsin.','oda sınırı');
select throws_ok($$select oda_kapat((select a from t))$$,'P0001','Bu işlem için yetkin yok.','şef site admini değildir');

select pg_temp.ol(5);
select throws_ok($$select anket_ac((select a from t),'s',array['a','b'])$$,'P0001','Bu işlem için yetkin yok.','admin oyuna karışmaz');
select lives_ok($$select engelle(pg_temp.id(4),true)$$,'admin engeller');
select pg_temp.ol(4);
select throws_ok($$select oda_kur('Yeni',false,false)$$,'P0001','Bu işlem için yetkin yok.','engelli yazamaz');
select pg_temp.ol(5);
select oda_kapat((select a from t));
select pg_temp.ol(1);
select throws_ok($$select mesaj_yaz((select a from t),'x')$$,'P0001','Bu işlem için yetkin yok.','kapatılan odaya yazılmaz');
select * from finish();
rollback;
