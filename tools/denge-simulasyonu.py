"""Çağ ilerleme hızı simülasyonu. Kullanım: python tools/denge-simulasyonu.py 120 15 (görev tabanı, saat çarpanı); KC=0.5 yeni keşif maliyet çarpanı.
Görev kataloğunu GorevTanimlari.cs'ten okur; N oyunculu, günde 2 görev yapan, %80 aktif bir köyde her çağın kaçıncı günde açıldığını yazar."""
import re,random,sys
src=open('src/Dunya20.Oyun/GorevTanimlari.cs',encoding='utf-8').read()
tasks=[]
for m in re.finditer(r'new\("([a-z_]+)", "([a-z]+)", "[^"]+", ([\d.]+), "([a-z]+)", ([\d.]+)m?(?:, ("[a-z]+"|null), (\d+))?',src):
    k,mes,saat,odul,mik=m.group(1),m.group(2),float(m.group(3)),m.group(4),float(m.group(5))
    if 'Seviye' in src[m.start():m.start()+400].split('\n')[0]: pass
    tasks.append(dict(k=k,mes=mes,saat=saat,odul=odul,mik=mik))
cat=open('src/Dunya20.Veri/Tablolar.cs',encoding='utf-8').read()
era_of={}
for m in re.finditer(r'new\("([a-z]+)", "[^"]+", (\d)\)',cat): era_of[m.group(1)]=int(m.group(2))
for m in re.finditer(r'new\("([a-z]+)", "[^"]+", "[^"]+"|', ''): pass
kes=[(m.group(1),int(m.group(2)),m.group(3)) for m in re.finditer(r'new\("([a-z]+)", "[^"]+", (\d+), (?:"([a-z]+)"|null), "',src)]
import os
KC=float(os.environ.get('KC','1'))
eski={'mizrak','ot','comlek','evcil','tarim','kerpic'}
cost={k:(c if k in eski else int(c*KC)) for k,c,_ in kes}
print(len(tasks),"görev",len(era_of),"meslek",len(kes),"keşif")
BONUS_BASE=float(sys.argv[1]) if len(sys.argv)>1 else 60; BONUS_SAAT=float(sys.argv[2]) if len(sys.argv)>2 else 10
ESIK=[300,600,1000,1500,2100,2800,3600]   # KoyKurallari.Caglar ile aynı olmalı   # cag2..cag8 (kümülatif)
GEREK={2:['tarim','evcil'],3:['tunc'],4:['demir'],5:['para','yasa'],6:['lonca'],7:['fabrika'],8:['elektrik']}
pre={k:p for k,_,p in kes}
def zincir(k,s=None):
    s=s if s is not None else set()
    if k in s: return s
    s.add(k)
    if pre.get(k): zincir(pre[k],s)
    return s
def kesif_gerekli(era):
    s=set()
    for e in range(2,era+1):
        for k in GEREK[e]: zincir(k,s)
    return s
def simule(N=10,hak=2,aktif=0.8,seed=1):
    random.seed(seed); gp=0; kp=10; day=0; era=1; done=set(); sonuc={}
    # bina ve keşif bonusları: keşifler yapılınca +15, bina seviyesi +10 (toplam 24 seviye, ilk 60 günde yavaşça)
    bina=0
    while era<8 and day<700:
        day+=1
        elig=[t for t in tasks if era_of.get(t['mes'],0) and era_of[t['mes']]<=era]
        for _ in range(int(N*hak*aktif)):
            t=random.choice(elig)
            prod=t['mik'] if t['odul'] in('yiyecek','odun','tas','ot','hazine') else 0
            gp+=(prod+BONUS_BASE+BONUS_SAAT*t['saat'])/100
            if t['odul']=='kesif': kp+=t['mik']
            if t['odul']=='sefer': kp+=4
        if bina<24 and day%2==0: bina+=1; gp+=10
        # halk oylaması: günde bir, alınabilir en ucuz gerekli keşif
        gerekli=sorted(kesif_gerekli(min(8,era+1)),key=lambda k:cost[k])
        for k in gerekli:
            if k in done: continue
            if pre.get(k) and pre[k] not in done: continue
            if kp>=cost[k]: kp-=cost[k]; done.add(k); gp+=15
            break
        # yan keşifler
        nxt=era+1
        # çağ yalnızca yıl sonunda (7 günde bir) değerlendirilir; üretim hedefi kişi başı günde 6 birimdir ve aktif oyuncular genelde aşar
        if day%7==0 and nxt<=8 and gp>=ESIK[nxt-2] and all(k in done for k in GEREK[nxt]): era=nxt; sonuc[era]=day
    return sonuc
for N in (5,10,20):
    r=[simule(N,seed=s) for s in range(5)]
    print("N=%d"%N,{e:round(sum(x.get(e,999) for x in r)/5) for e in range(2,9)})
