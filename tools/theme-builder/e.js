const arc=(cx,cy,r,a0,a1)=>{const p=pol(cx,cy,r,a0),q=pol(cx,cy,r,Math.min(a1,a0+359.9));return`M${p[0]} ${p[1]}A${r} ${r} 0 ${a1-a0>180?1:0} 1 ${q[0]} ${q[1]}`};
const wedge=(cx,cy,r,a0,a1)=>{const p=pol(cx,cy,r,a0),q=pol(cx,cy,r,a1);return`M${cx} ${cy}L${p[0]} ${p[1]}A${r} ${r} 0 0 1 ${q[0]} ${q[1]}Z`};

add('Graffiti','Spray paint on brick; the white roller stripe is usage',()=>{const r=rng(68);let b=R(0,0,1920,480,'#3d1f18');for(let w=0;w<12;w++)for(let q=-1;q<25;q++)b+=R(q*80+(w%2?40:0)+2,w*40+2,76,36,mix('#7a3b2a','#9c5238',r()),3);
return b+R(0,0,1920,480,'#000',0,'opacity=".4"')+each((d,x,i)=>{const a=x-320,c=['#ff4df0','#3df2ff','#e9ff3d'][i],F='Sedgwick Ave Display',M='Permanent Marker';
return C(a+160,110,130,c,'opacity=".3" filter="url(#b30)"')+T(a+24,150,150,d.k,'#0b0b0b',F,'stroke="#0b0b0b" stroke-width="16" stroke-linejoin="round" data-bg="1"')+T(a+24,150,150,d.k,c,F)+seq(5).map(j=>R(a+50+j*50,156,7,20+r()*60,c,3.5)).join('')
+R(a+24,300,290,44,'#0b0b0b',6,'opacity=".6"')+R(a+24,300,290*d.u/100,44,'#fff',6)+seq(3).map(j=>R(a+40+j*70*d.u/100,340,6,14+r()*40,'#fff',3)).join('')+T(a+24,430,30,'USAGE STRIPE','#fff',M,'opacity=".8" data-bg="1"')
+stack(d,a+350,{f:M,c:'#fff',m:c,w:400,lw:400,y:104,dy:124,k:.7,g:92})})});

add('Vinyl','Records: the coloured edge and the tonearm show usage',()=>R(0,0,1920,480,'#1c1410')+grain(.2)+each((d,x,i)=>{const a=x-320,cx=a+216,cy=240,c=['#ff5a36','#36c5ff','#ffc936'][i],p=pol(cx,cy,196-d.u*1.05,62);
return C(cx+6,cy+8,206,'#000','opacity=".5" filter="url(#b8)"')+C(cx,cy,204,'#0c0c0c')+seq(14).map(j=>C(cx,cy,92+j*8,'none',`stroke="#2a2a2a" stroke-width="${j%4?1:2.5}"`)).join('')+P(arc(cx,cy,198,0,d.u*3.6),'none',c,9,'stroke-linecap="round"')
+P(`M${cx-150} ${cy-90}A175 175 0 0 1 ${cx-60} ${cy-164}`,'none','#fff',3,'opacity=".18"')
+C(cx,cy,84,c)+T(cx,cy-34,32,d.k,'#111','Righteous',mid)+C(cx,cy-18,4,'#111')+N(cx,cy+36,62,d.u,'%','#111',Tk,mid+' font-weight="700"',.5)+T(cx,cy+62,18,'USAGE','#111',BC2,mid+' font-weight="700" letter-spacing="2"')
+L(a+418,40,p[0],p[1],'#c9c9c9',8,'stroke-linecap="round"')+C(a+418,40,22,'#888','stroke="#ddd" stroke-width="4"')+G(R(-14,-24,28,48,'#ddd',4),`transform="translate(${p[0]} ${p[1]}) rotate(28)"`)
+stack(d,a+456,{f:Tk,lf:BC2,c:'#fff',m:c,w:600,lw:600,y:120,dy:118,k:.9,g:92})}));

add('Lava Lamp','Blobs rise higher as usage climbs',()=>R(0,0,1920,480,'#160a24')+each((d,x,i)=>{const a=x-320,cx=a+150,c=['#ff3d7f','#3dffb0','#ffb03d'][i],c2=['#4a0a32','#0a3440','#4a240a'][i],r=rng(700+i),h=d.u/100*300,gl=`M${cx-52} 60L${cx+52} 60L${cx+92} 380L${cx-92} 380Z`;
return `<clipPath id="z70${i}"><path d="${gl}"/></clipPath>`+C(cx,230,190,c,'opacity=".22" filter="url(#b70)"')+P(gl,c2)
+G(G(C(cx,396,70,c)+seq(Math.max(2,Math.round(d.u/8))).map(()=>`<ellipse cx="${cx+(r()-.5)*90}" cy="${380-r()*h}" rx="${18+r()*20}" ry="${22+r()*26}" fill="${c}"/>`).join(''),'filter="url(#g6)"'),`clip-path="url(#z70${i})"`)
+P(`M${cx-40} 70L${cx-24} 70L${cx-50} 360L${cx-74} 360Z`,'#fff','none',0,'opacity=".12"')+P(`M${cx-54} 60L${cx-40} 14h80L${cx+54} 60Z`,'#c9ccd4')+P(`M${cx-94} 380h188l-30 70h-128z`,'#c9ccd4')+R(cx-112,448,224,16,'#9a9da6',6)
+L(cx+112,380,cx+112,80,'#fff',2,'opacity=".4"')+L(cx+104,380-h,cx+124,380-h,c,4)+T(cx+130,388-h,24,d.u+'%',c,BC2,'font-weight="700" data-bg="1"')
+T(a+350,84,62,d.k,c,'Righteous')+stack(d,a+350,{f:'Outfit',lf:BC2,c:'#fff',m:c,w:700,lw:600,y:132,dy:110,k:.8,g:90})}));

add('Bookshelf','Each reading is a book; a longer book means a higher number',()=>`<defs>${lg('z71',[[0,'#5b3a1e'],[1,'#3a2410']])}</defs>`+R(0,0,1920,480,'#2a1a0c')+seq(48).map(j=>L(j*40,0,j*40,480,'#231508',2)).join('')+R(0,440,1920,40,'url(#z71)')+R(0,436,1920,6,'#7a5230')+each((d,x,i)=>{const a=x-320,F='Fraunces',cs=['#8c1c13','#1d4e89','#2d6a4f'],g='#f6d58a';
return R(a+20,16,230,56,'#c9a227',6)+R(a+26,22,218,44,'none',4,'stroke="#5b3a1e" stroke-width="2"')+T(a+135,60,42,d.k,'#2a1a0c',F,mid+' font-weight="800" letter-spacing="6"')
+S3(d).map(([l,v,u,f],j)=>{const y=84+j*118,w=250+f*350,c=cs[(j+i)%3];return R(a+20,y+6,w+8,104,'#f4ecd8',4)+seq(5).map(q=>L(a+w,y+20+q*18,a+w+26,y+20+q*18,'#cfc3a5',2)).join('')+R(a+20,y,w,116,c,6)+R(a+32,y,10,116,g,0,'opacity=".8"')+R(a+w-22,y,6,116,g,0,'opacity=".8"')
+T(a+58,y+46,26,l,g,BC2,'font-weight="700" letter-spacing="3"')+N(a+w-36,y+96,j==2&&d.k=='RAM'?62:76,v,j?u:'°C','#fff',F,end+' font-weight="800"',.42,g)}).join('')}));

add('Elements','Periodic-table tiles: Gp, Rm and Cp',()=>R(0,0,1920,480,'#0f1720')+each((d,x,i)=>{const a=x-320,F='Outfit',sym=['Gp','Rm','Cp'][i],nm=['GRAPHICS','MEMORY','PROCESSOR'][i],c=['#ff7a59','#59c3ff','#ffd359'][i],k='#0f1720',tc=d.t>75?'#ff6b6b':d.t>55?'#ffb84d':'#6be38a';
const tile=(tx,ty,w,h,l,v,u,fs,fc)=>R(tx,ty,w,h,fc,10)+T(tx+18,ty+42,26,l,k,BC2,'font-weight="700" letter-spacing="2"')+N(tx+w-18,ty+h-24,fs,v,u,k,F,end+' font-weight="700"',.42);
return R(a+16,16,262,448,c,12)+T(a+36,58,26,'USAGE %',k,BC2,'font-weight="700" letter-spacing="2"')+T(a+34,146,96,d.u,k,F,'font-weight="700"')+R(a+36,166,222*d.u/100,12,k,6)+R(a+36,166,222,12,'none',6,`stroke="${k}" stroke-width="2"`)
+T(a+147,326,150,sym,k,F,mid+' font-weight="700" data-bg="1"')+T(a+147,398,24,nm,k,BC2,mid+' font-weight="700" letter-spacing="4" data-bg="1"')+T(a+147,448,46,d.k,k,F,mid+' font-weight="700" letter-spacing="4"')
+tile(a+294,16,330,216,'TEMP',d.t,'°C',124,tc)+tile(a+294,248,330,216,d.pl,d.p,d.pu,d.k=='RAM'?92:124,'#e9eef5')}));

add('Forecast','TV weather: sunny when idle, stormy under load',()=>`<defs>${lg('z73',[[0,'#0b3d91'],[1,'#1e88e5']])}</defs>`+R(0,0,1920,480,'url(#z73)')+each((d,x,i)=>{const a=x-320,F='Outfit',cx=a+160,cy=206,lv=d.u>75?2:d.u>45?1:0,msg=['CALM AND CLEAR','PARTLY BUSY','HEAVY LOAD STORM'][lv];
const sun=(sx,sy,r)=>seq(12).map(j=>tick(sx,sy,r+10,r+30,j*30,'#ffd54a',7)).join('')+C(sx,sy,r,'#ffd54a'),cloud=(q,w,c)=>C(q-50,w+16,36,c)+C(q,w-10,54,c)+C(q+56,w+10,42,c)+R(q-86,w+10,184,44,c,22);
return R(a+16,16,608,448,'#fff',18,'opacity=".12"')+R(a+16,16,608,70,'#06255e',18)+R(a+16,60,608,26,'#06255e')+T(a+36,68,48,d.k,'#fff',F,'font-weight="700" letter-spacing="2"')+T(a+606,62,24,msg,'#ffd54a',BC2,end+' font-weight="700" letter-spacing="2" data-bg="1"')
+(lv==0?sun(cx,cy,62):lv==1?sun(cx+44,cy-40,42)+cloud(cx-10,cy+20,'#fff'):cloud(cx,cy-20,'#5d6b82')+P(`M${cx+6} ${cy+30}l-34 54h26l-16 46l50 -66h-28l20 -34z`,'#ffd54a')+seq(5).map(j=>L(cx-80+j*40,cy+46,cx-92+j*40,cy+78,'#9fd0ff',5,'stroke-linecap="round"')).join(''))
+T(a+330,126,24,'TEMP','#cfe3ff',BC2,'font-weight="700" letter-spacing="3"')+N(a+326,286,170,d.t,'°C','#fff',F,'font-weight="700"',.3)
+L(a+36,336,a+604,336,'#fff',2,'opacity=".4"')+L(a+320,352,a+320,448,'#fff',2,'opacity=".4"')
+T(a+36,372,24,'USAGE','#cfe3ff',BC2,'font-weight="700" letter-spacing="3"')+N(a+300,448,80,d.u,'%','#fff',F,end+' font-weight="700"',.45)+T(a+340,372,24,d.pl,'#cfe3ff',BC2,'font-weight="700" letter-spacing="3"')+N(a+604,448,d.k=='RAM'?60:80,d.p,d.pu,'#fff',F,end+' font-weight="700"',.45)}));

add('Pizzeria','A full pie at 100%: slices appear as usage rises',()=>`<defs><pattern id="z74" width="80" height="80" patternUnits="userSpaceOnUse"><rect width="80" height="80" fill="#f4efe6"/><rect width="40" height="40" fill="#c8323c"/><rect x="40" y="40" width="40" height="40" fill="#c8323c"/></pattern></defs>`+R(0,0,1920,480,'url(#z74)')+R(0,0,1920,480,'#2a0d0d',0,'opacity=".3"')+each((d,x,i)=>{const a=x-320,cx=a+196,cy=240,n=Math.round(d.u/10),r=rng(740+i),F='Fredoka';
return C(cx+4,cy+8,190,'#000','opacity=".4" filter="url(#b8)"')+C(cx,cy,188,'#efeae0')+C(cx,cy,156,'none','stroke="#d2ccbf" stroke-width="2"')
+seq(n).map(j=>{const a0=j*36+2,a1=j*36+34,m=j*36+18;return P(wedge(cx,cy,172,a0,a1),'#d9963a')+P(wedge(cx,cy,154,a0+1,a1-1),'#f6cf5a')+[[112,-8],[72,7],[128,9]].map(([rr,da])=>{const[p,q]=pol(cx,cy,rr,m+da);return C(p,q,rr>100?13:11,'#b3261e','stroke="#7d140e" stroke-width="2"')}).join('')+seq(3).map(()=>{const[p,q]=pol(cx,cy,60+r()*80,m+(r()-.5)*22);return C(p,q,3.5,'#2f7d32')}).join('')}).join('')
+C(cx,cy,40,'#fff','stroke="#c8323c" stroke-width="4"')+T(cx,cy+12,34,d.u+'%','#c8323c',F,mid+' font-weight="700" data-bg="1"')
+R(a+396,20,232,440,'#fffaf0',10,'stroke="#c8323c" stroke-width="4"')+T(a+512,76,54,d.k,'#c8323c',F,mid+' font-weight="700"')+L(a+416,92,a+608,92,'#c8323c',2,'stroke-dasharray="6 6"')+stack(d,a+416,{f:F,c:'#2a0d0d',m:'#c8323c',w:700,lw:600,y:130,dy:110,k:.72,g:92})}));

add('Toaster','The toast gets darker (and more worried) as the part heats up',()=>`<defs><pattern id="z75" width="60" height="60" patternUnits="userSpaceOnUse"><rect width="60" height="60" fill="#bfe3e0"/><rect width="58" height="58" fill="#d3efec" rx="4"/></pattern></defs>`+R(0,0,1920,480,'url(#z75)')+R(0,444,1920,36,'#8a6a4a')+each((d,x,i)=>{const a=x-320,cx=a+170,h=Math.min(1,Math.max(0,(d.t-30)/55)),tc=mix('#f6dfae','#4a260c',h),cr=mix('#c98a3c','#2a1405',h),k=h>.5?'#fff3dc':'#4a260c',F='Fredoka',my=h>.6?-1:h>.3?0:1;
return P(`M${cx-104} 320V124q-40 -70 30 -84q74 -22 148 0q70 14 30 84V320Z`,tc,cr,12,'stroke-linejoin="round"')
+C(cx-44,150,13,k)+C(cx+44,150,13,k)+P(`M${cx-34} 200q34 ${my*30} 68 0`,'none',k,7,'stroke-linecap="round"')+(h>.6?P(`M${cx+84} 100q-12 22 0 30q12 -8 0 -30z`,'#7fd0ff'):'')+T(cx,272,48,d.t+'°C',k,F,mid+' font-weight="700" data-bg="1"')
+R(cx-150,300,300,150,'#d9dde3',26)+R(cx-150,300,300,36,'#b9bec7',18)+R(cx-116,300,232,12,'#3a3d44',6)+R(cx+130,350,36,16,'#3a3d44',8)+C(cx-100,404,16,'#3a3d44')+T(cx+24,414,28,d.k+' TOASTER','#6a707b',BC2,mid+' font-weight="700" letter-spacing="2" data-bg="1"')
+T(a+352,86,62,d.k,'#3a3d44',F,'font-weight="700"')+stack(d,a+352,{f:F,c:'#2a1a10',m:'#b3541e',w:700,lw:600,y:134,dy:108,k:.8,g:90})}));

add('Abduction','A flying saucer lifts the cow higher as usage climbs',()=>`<defs>${lg('z76',[[0,'#060a1c'],[1,'#1a2a4a']])}${lg('z76b',[[0,'#b6ff8a',.75],[1,'#b6ff8a',.08]])}</defs>`+R(0,0,1920,480,'url(#z76)')+stars(76,200,330)+P('M0 430Q480 380 960 424T1920 410V480H0Z','#0e2a14')+each((d,x,i)=>{const a=x-320,cx=a+150,cy=396-d.u*2.5,c='#b6ff8a';
const cow=G(`<ellipse cx="0" cy="0" rx="40" ry="24" fill="#fff"/>`+C(-10,-6,10,'#222')+C(16,6,8,'#222')+R(-30,16,8,22,'#fff',3)+R(-12,18,8,22,'#fff',3)+R(10,18,8,22,'#fff',3)+R(26,16,8,22,'#fff',3)+C(46,-14,16,'#fff')+`<ellipse cx="54" cy="-8" rx="9" ry="7" fill="#f7a8b8"/>`+C(44,-18,2.5,'#222')+P('M36 -28l-8 -10M52 -30l6 -10','none','#fff',4,'stroke-linecap="round"')+P('M-40 -4q-14 -6 -12 -22','none','#fff',4,'stroke-linecap="round"'),`transform="translate(${cx-6} ${cy}) rotate(${-12+i*10})"`);
return P(`M${cx-34} 96L${cx+34} 96L${cx+116} 440L${cx-116} 440Z`,'url(#z76b)')+seq(11).map(j=>L(cx+124,396-j*25,cx+(j%5?134:144),396-j*25,'#fff',2,'opacity=".6"')+(j%5?'':T(cx+150,403-j*25,20,j*10,'#fff',BC2,'opacity=".7" font-weight="600" data-bg="1"'))).join('')+cow
+`<ellipse cx="${cx}" cy="50" rx="54" ry="34" fill="#9fe8ff" opacity=".85"/><ellipse cx="${cx}" cy="78" rx="130" ry="26" fill="#8a93a8"/><ellipse cx="${cx}" cy="72" rx="130" ry="22" fill="#c3cad9"/>`+seq(7).map(j=>C(cx-96+j*32,86-Math.abs(3-j)*3,6,j%2?'#ffd54a':'#ff5a8a','filter="url(#g3)"')).join('')
+T(a+356,84,58,d.k,c,'Righteous')+stack(d,a+356,{f:Tk,lf:BC2,c:'#fff',m:c,w:600,lw:600,y:130,dy:112,k:.92,g:92})}));

add('Boba','Bubble tea: the cup is as full as the part is busy',()=>R(0,0,1920,480,'#fde8d7')+seq(60).map(j=>C((j*173)%1920,(j*97)%480,10,'#fbd3bd')).join('')+each((d,x,i)=>{const a=x-320,cx=a+160,c=['#b98ad6','#8fc96a','#f09a4a'][i],dk=['#5a2d82','#2f6b1c','#8a4310'][i],r=rng(770+i),top=110,bot=440,fy=bot-(bot-top)*d.u/100,F='Fredoka',wx=y=>70+(bot-y)/(bot-top)*40,cup=`M${cx-110} ${top}L${cx+110} ${top}L${cx+70} ${bot}Q${cx} ${bot+14} ${cx-70} ${bot}Z`;
return `<clipPath id="z77${i}"><path d="${cup}"/></clipPath>`+G(R(cx+26,10,22,420,dk,6),`transform="rotate(8 ${cx+36} 220)"`)
+G(R(cx-120,top,240,340,'#fff',0,'opacity=".6"')+R(cx-120,fy,240,400,c)+R(cx-120,fy,240,10,'#fff',0,'opacity=".4"')+seq(26).map(()=>{const yy=bot-8-r()*Math.min(90,bot-fy-10);return C(cx+(r()-.5)*2*(wx(yy)-14),yy,11,'#2a1408')}).join(''),`clip-path="url(#z77${i})"`)
+P(cup,'none',dk,6,'stroke-linejoin="round"')+R(cx-124,top-22,248,26,dk,10)+P(`M${cx-84} ${top+30}L${cx-62} ${bot-40}`,'none','#fff',10,'stroke-linecap="round" opacity=".5"')
+C(cx-24,250,7,'#2a1408')+C(cx+24,250,7,'#2a1408')+P(`M${cx-12} 268q12 12 24 0`,'none','#2a1408',5,'stroke-linecap="round"')+C(cx-46,270,10,'#ff8fa3','opacity=".7"')+C(cx+46,270,10,'#ff8fa3','opacity=".7"')
+T(a+330,84,62,d.k,dk,F,'font-weight="700"')+stack(d,a+330,{f:F,c:'#3a2010',m:dk,w:700,lw:600,y:132,dy:110,k:.82,g:90})}));

add('Wanted','Old-West posters nailed to the saloon wall',()=>R(0,0,1920,480,'#4a2f1a')+seq(13).map(j=>R(j*160,0,156,480,j%2?'#5a3a20':'#523419')+C(j*160+20,30,4,'#2a1a0c')+C(j*160+20,450,4,'#2a1a0c')).join('')+each((d,x,i)=>{const a=x-320,k='#2a1a0c',F='Rye';
return G(R(a+30,14,580,452,'#e9d3a1',4),'filter="url(#sh)"')+R(a+44,28,552,424,'none',2,`stroke="${k}" stroke-width="3"`)+C(a+320,22,7,'#777')
+T(a+320,96,72,'WANTED',k,F,mid+' letter-spacing="8" data-bg="1"')+T(a+320,128,22,'FOR RUNNING HOT ACROSS THREE COUNTIES',k,BC2,mid+' font-weight="700" letter-spacing="2" data-bg="1"')+L(a+60,142,a+580,142,k,3)
+R(a+60,158,200,216,'#d4b97e',0,`stroke="${k}" stroke-width="3"`)+icon(i,a+160,266,k,.95)+T(a+160,430,54,d.k,k,F,mid)
+stack(d,a+290,{f:'Bitter',c:k,m:'#8a1c13',w:800,lw:700,y:178,dy:94,k:.72,g:92})}));

add('License Plates','Stamped metal plates; the sticker shows usage',()=>R(0,0,1920,480,'#3a3f47')+grain(.3)+each((d,x,i)=>{const a=x-320,[bg,fg]=[['#f4f1e4','#1b3a8a'],['#12325a','#ffd23f'],['#f6c21a','#111111']][i],F='Staatliches',emb=(tx,ty,s,t,e='')=>T(tx+3,ty+3,s,t,'#000',F,e+' opacity=".3" data-bg="1"')+T(tx,ty,s,t,fg,F,e);
return G(R(a+16,20,608,440,bg,34),'filter="url(#sh)"')+R(a+30,34,580,412,'none',24,`stroke="${fg}" stroke-width="5"`)+[[a+110,64],[a+530,64]].map(([p,q])=>C(p,q,11,'#2a2d33')+C(p,q,5,'#9aa0a8')).join('')
+emb(a+320,84,50,d.k+' STATE',mid+' letter-spacing="6"')+emb(a+60,136,30,'TEMP','letter-spacing="3"')+N(a+59,311,190,d.t,'°C','#000',F,'opacity=".3" data-bg="1"',.4)+N(a+56,308,190,d.t,'°C',fg,F,'',.4)
+G(R(-92,-62,184,124,d.u>80?'#e33':d.u>50?'#f39c12':'#2e9e4f',10,'stroke="#fff" stroke-width="3"')+T(0,-26,24,'USAGE','#fff',BC2,mid+' font-weight="700" letter-spacing="3"')+T(0,44,76,d.u+'%','#fff',F,mid),`transform="translate(${a+500} 226) rotate(4)"`)
+L(a+56,330,a+584,330,fg,3)+emb(a+60,400,34,d.pl,'letter-spacing="3"')+N(a+580,416,d.k=='RAM'?84:96,d.p,d.pu,fg,F,end,.5)}));

add('Receipt','Till receipts: every reading is a line item',()=>R(0,0,1920,480,'#2b2f36')+each((d,x,i)=>{const a=x-320,F='IBM Plex Mono',k='#1b1b1b',r=rng(800+i);let bx=a+70,bar='';while(bx<a+560){const w=2+(r()*3|0)*2;bar+=R(bx,396,w,44,k);bx+=w+2+(r()*3|0)*2}
return G(P(`M${a+40} 0H${a+600}V462${seq(56).map(j=>`l-10 ${j%2?12:-12}`).join('')}Z`,'#f7f5ee'),'filter="url(#sh)"')+T(a+320,52,44,'*** '+d.k+' ***',k,F,mid+' font-weight="700"')+T(a+320,80,20,'L3 DEBLOAT MART  ·  TILL 0'+(i+1),k,F,mid+' font-weight="600" data-bg="1"')+L(a+64,96,a+576,96,k,2,'stroke-dasharray="8 6"')
+S3(d).map(([l,v,u],j)=>{const y=176+j*92;return T(a+64,y,30,l,k,F,'font-weight="600"')+L(a+190,y-4,a+330,y-4,k,2,'stroke-dasharray="2 8"')+N(a+576,y,j==2&&d.k=='RAM'?64:78,v,j?u:'°C',k,F,end+' font-weight="700"',.45)}).join('')
+L(a+64,382,a+576,382,k,2,'stroke-dasharray="8 6"')+bar}));

add('Trading Cards','Collectable cards with a holo frame',()=>`<defs>${lg('z81',[[0,'#ff6ad5'],[.25,'#c774e8'],[.5,'#ad8cff'],[.75,'#8795e8'],[1,'#94d0ff']])}</defs>`+R(0,0,1920,480,'#12101f')+each((d,x,i)=>{const a=x-320,c=['#e84a3a','#3a8ee8','#e8b83a'][i],k='#1a1a22',F='Outfit';
return G(R(a+20,10,600,460,'url(#z81)',22),'filter="url(#sh)"')+R(a+34,24,572,432,'#f3efe2',12)+R(a+34,24,572,64,c,12)+R(a+34,60,572,28,c)+T(a+52,72,46,d.k,'#fff',F,'font-weight="700" letter-spacing="2"')+T(a+470,70,22,'USAGE','#fff',BC2,end+' font-weight="700" letter-spacing="2"')+N(a+590,76,54,d.u,'%','#fff',F,end+' font-weight="700"',.5)
+R(a+50,102,250,180,k,8,'stroke="url(#z81)" stroke-width="5"')+C(a+175,192,70,c,'opacity=".45" filter="url(#b8)"')+icon(i,a+175,192,'#fff',.9)
+R(a+50,300,250,22,'#d9d3c0',11)+R(a+50,300,250*d.u/100,22,c,11)+T(a+50,356,22,['Basic · Graphics type','Basic · Memory type','Basic · Processor type'][i],k,BC2,'font-weight="600" data-bg="1"')
+[['TEMP',d.t,'°C',96],[d.pl,d.p,d.pu,d.k=='RAM'?78:96]].map(([l,v,u,fs],j)=>{const y=102+j*178;return R(a+316,y,274,164,'#fff',10,`stroke="${c}" stroke-width="3"`)+T(a+334,y+38,24,l,c,BC2,'font-weight="700" letter-spacing="3"')+N(a+574,y+142,fs,v,u,k,F,end+' font-weight="700"',.42)}).join('')
+T(a+50,440,20,'L3-0'+(i+1)+'/003  ★',k,BC2,'font-weight="600" data-bg="1"')}));

add('Trading Desk','Each part is a stock: the chart ends at its usage',()=>R(0,0,1920,480,'#0a0e14')+each((d,x,i)=>{const a=x-320,r=rng(820+i),F='IBM Plex Mono',g='#22c55e',rd='#ef4444',n=16,W=340,H=330,y0=110,Y=q=>y0+H-q/100*H,up=d.u>=50;let v=Math.max(8,Math.min(92,d.u-(r()-.3)*40)),o='';
for(let j=0;j<n;j++){const op=v,cl=j==n-1?d.u:Math.max(4,Math.min(96,v+(d.u-v)*.25+(r()-.5)*24)),hi=Math.min(100,Math.max(op,cl)+r()*8),lo=Math.max(0,Math.min(op,cl)-r()*8),c=cl>=op?g:rd,xx=a+30+j*20;o+=L(xx+7,Y(hi),xx+7,Y(lo),c,2)+R(xx,Y(Math.max(op,cl)),14,Math.max(3,Math.abs(Y(op)-Y(cl))),c,1);v=cl}
return R(a+10,10,620,460,'#0f151d',8,'stroke="#1e2a38" stroke-width="2"')+seq(5).map(j=>L(a+24,y0+j*H/4,a+24+W,y0+j*H/4,'#1e2a38',1)+T(a+24+W+6,y0+j*H/4+6,18,100-j*25,'#5b6b7d',F,'data-bg="1"')).join('')+o+L(a+24,Y(d.u),a+24+W,Y(d.u),'#fff',1.5,'stroke-dasharray="4 4"')
+T(a+26,72,54,d.k,'#fff',F,'font-weight="700"')+T(a+160,40,20,'USAGE','#8aa0b8',F,'font-weight="600"')+N(a+158,88,52,d.u,'%',up?g:rd,F,'font-weight="700"',.5)+P(up?`M${a+290} 84l16 -30l16 30z`:`M${a+290} 54l16 30l16 -30z`,up?g:rd)
+T(a+424,150,22,'TEMP','#8aa0b8',F,'font-weight="600"')+N(a+614,232,84,d.t,'°C','#fff',F,end+' font-weight="700"',.42)+L(a+424,264,a+614,264,'#1e2a38',2)+T(a+424,312,22,d.pl,'#8aa0b8',F,'font-weight="600"')+N(a+614,394,d.k=='RAM'?54:74,d.p,d.pu,'#fff',F,end+' font-weight="700"',.42)}));

add('Hourglass','Sand in the bottom bulb is usage',()=>R(0,0,1920,480,'#0f2a2e')+each((d,x,i)=>{const a=x-320,cx=a+160,c='#f0c46a',F='Fraunces',u=d.u/100,top=60,mY=240,bot=420,w=120,by=bot-Math.sqrt(u)*(bot-mY-10),ty=top+10+Math.sqrt(u)*(mY-top-30);
const gl=`M${cx-w} ${top}H${cx+w}Q${cx+w} ${mY-70} ${cx+10} ${mY}Q${cx+w} ${mY+70} ${cx+w} ${bot}H${cx-w}Q${cx-w} ${mY+70} ${cx-10} ${mY}Q${cx-w} ${mY-70} ${cx-w} ${top}Z`;
return `<clipPath id="z83${i}"><path d="${gl}"/></clipPath>`+P(gl,'#fff','none',0,'opacity=".08"')+G(R(cx-w,ty,2*w,mY-ty,c)+R(cx-w,by,2*w,bot-by,c)+P(`M${cx-w} ${by+2}Q${cx} ${by-50} ${cx+w} ${by+2}Z`,c)+R(cx-3,mY,6,bot-mY,c),`clip-path="url(#z83${i})"`)
+P(gl,'none','#cfe9ec',4)+R(cx-w-20,top-24,2*w+40,24,'#8a5a2b',6)+R(cx-w-20,bot,2*w+40,24,'#8a5a2b',6)+R(cx-w-10,top,8,bot-top,'#6b4420')+R(cx+w+2,top,8,bot-top,'#6b4420')
+T(cx,by+(bot-by)/2+16,40,d.u+'%','#0f2a2e','Outfit',mid+' font-weight="700" data-bg="1"')
+T(a+336,84,60,d.k,c,F,'font-weight="800" letter-spacing="3"')+stack(d,a+336,{f:F,c:'#fff',m:c,w:800,lw:600,lf:BC2,y:132,dy:110,k:.8,g:90})}));

add('Pharaoh','Carved in sandstone; gold sun discs count usage',()=>{const r=rng(84);return `<defs>${lg('z84',[[0,'#d9b676'],[1,'#b98f4e']])}</defs>`+R(0,0,1920,480,'url(#z84)')+seq(500).map(()=>C(r()*1920,r()*480,1+r()*2,r()>.5?'#a67f42':'#e6c88e','opacity=".6"')).join('')
+each((d,x,i)=>{const a=x-320,F='Cinzel',ink='#3a2510',n=Math.round(d.u/10);
return R(a+22,22,596,436,'none',60,'stroke="#8a6630" stroke-width="6"')+R(a+25,25,596,436,'none',60,'stroke="#f0d9a6" stroke-width="2"')
+carve(a+320,98,70,d.k,F,mid+' font-weight="900" letter-spacing="14"',ink)+T(a+60,150,20,'USAGE',ink,F,'font-weight="700" letter-spacing="2" data-bg="1"')+seq(10).map(j=>{const px=a+166+j*44;return C(px,143,15,j<n?'#f2c230':'#a67f42',`stroke="${j<n?'#8a5a00':'#8a6630'}" stroke-width="3"`)+(j<n?C(px,143,5,'#8a5a00'):'')}).join('')
+S3(d).map(([l,v,u],j)=>{const y=244+j*86;return carve(a+62,y,30,l,F,'font-weight="700" letter-spacing="4"','#6b4a1e')+N(a+578,y,j==2&&d.k=='RAM'?60:72,v,j?u:'°C',ink,F,end+' font-weight="900"',.42)}).join('')})});
