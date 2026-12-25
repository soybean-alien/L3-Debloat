add('Manuscript','Illuminated page: gold initials, red labels, ten diamonds of usage',()=>{const r=rng(85);return R(0,0,1920,480,'#ead9b0')+seq(300).map(()=>C(r()*1920,r()*480,2+r()*6,'#dcc894','opacity=".5"')).join('')+each((d,x,i)=>{const a=x-320,k='#2a1a0c',rb='#a3201a',gd='#d9b13a',bl='#1d3f8a',n=Math.round(d.u/10);
return R(a+24,24,210,210,bl,6,`stroke="${gd}" stroke-width="8"`)+seq(4).map(j=>C(a+24+(j%2)*210,24+(j>>1)*210,12,gd,`stroke="${k}" stroke-width="2"`)).join('')+P(`M${a+44} 210q40 -60 10 -110t30 -60`,'none',gd,4)+P(`M${a+214} 50q-40 50 -10 100t-30 60`,'none',gd,4)
+T(a+129,196,190,d.k[0],gd,'UnifrakturCook',mid+' font-weight="700" data-bg="1"')+T(a+129,296,60,d.k,k,'Pirata One',mid+' letter-spacing="6"')
+T(a+129,344,24,'USAGE',rb,'MedievalSharp',mid+' data-bg="1"')+seq(10).map(j=>{const px=a+39+j*20;return P(`M${px} 362l9 14l-9 14l-9 -14z`,j<n?rb:'none',k,2)}).join('')+seq(2).map(j=>L(a+30,416+j*20,a+228,416+j*20,'#b9a678',2)).join('')
+L(a+262,24,a+262,456,rb,2)+rows(d,a+290,a+616,{f:'Pirata One',lf:'MedievalSharp',c:k,m:rb,w:400,lw:400,k:.9,y:140,dy:130,ls:30})})});

add('Bonsai','The tree grows more leaves as usage rises',()=>R(0,0,1920,480,'#f1ead9')+grain(.15)+each((d,x,i)=>{const a=x-320,cx=a+170,r=rng(860+i),k='#22201c',n=Math.round(d.u/3.5),F='Fraunces',spots=[[-80,-170],[26,-210],[96,-190],[-110,-140],[0,-150],[70,-130],[-40,-230]];
return C(cx+70,140,96,'#d9432f','opacity=".85"')+P(`M${cx-10} 380C${cx-40} 320 ${cx+40} 300 ${cx} 240C${cx-30} 200 ${cx-70} 210 ${cx-80} 170M${cx} 240C${cx+30} 200 ${cx+80} 200 ${cx+96} 150M${cx-4} 300C${cx+10} 250 ${cx+10} 210 ${cx+26} 130`,'none',k,14,'stroke-linecap="round" stroke-linejoin="round"')
+seq(n).map(j=>{const[sx,sy]=spots[j%7];return C(cx+sx+(r()-.5)*70,340+sy+(r()-.5)*50,16+r()*16,mix('#2f6b3a','#6fae4e',r()),'opacity=".92"')}).join('')
+P(`M${cx-90} 380h180l-20 52h-140z`,'#3a4a6b')+R(cx-100,372,200,14,'#2a3650',4)+R(cx-70,432,20,12,k)+R(cx+50,432,20,12,k)+T(cx,418,24,d.u+'% IN LEAF','#f1ead9',BC2,mid+' font-weight="700" letter-spacing="1" data-bg="1"')
+R(a+372,30,6,420,'#d9432f')+T(a+398,84,60,d.k,k,F,'font-weight="800" letter-spacing="4"')+stack(d,a+398,{f:F,lf:BC2,c:k,m:'#b3321f',w:800,lw:700,y:132,dy:110,k:.8,g:90})}));

const DG=['111101101101111','010110010010111','111001111100111','111001111001111','101101111001001','111100111001111','111100111101111','111001001001001','111101111101111','111101111001111'];
const xc=(x,y,s,c)=>L(x+s*.14,y+s*.14,x+s*.86,y+s*.86,c,s*.3,'stroke-linecap="round"')+L(x+s*.86,y+s*.14,x+s*.14,y+s*.86,c,s*.3,'stroke-linecap="round"');
const xs=(x,y,s,str,c)=>{let o='',q=x;for(const ch of ''+str){if(ch=='.'){o+=xc(q,y+4*s,s,c);q+=2*s;continue}const b=DG[+ch];for(let j=0;j<15;j++)if(b[j]=='1')o+=xc(q+(j%3)*s,y+(j/3|0)*s,s,c);q+=4*s}return o};
add('Cross-Stitch','Grandma embroidered your stats',()=>`<defs><pattern id="z87" width="12" height="12" patternUnits="userSpaceOnUse"><rect width="12" height="12" fill="#efe6d2"/><circle cx="0" cy="0" r="1.6" fill="#cdbf9f"/><circle cx="12" cy="0" r="1.6" fill="#cdbf9f"/><circle cx="0" cy="12" r="1.6" fill="#cdbf9f"/><circle cx="12" cy="12" r="1.6" fill="#cdbf9f"/></pattern></defs>`+R(0,0,1920,480,'url(#z87)')+each((d,x,i)=>{const a=x-320,c=['#b3261e','#1d4e9a','#2a7a3a'][i],F='Pixelify Sans',heart=(hx,hy)=>['01010','11111','11111','01110','00100'].map((row,w)=>[...row].map((b,q)=>b=='1'?xc(hx+q*9,hy+w*9,9,'#d9538a'):'').join('')).join('');
return seq(14).map(j=>xc(a+14+j*46,8,12,c)+xc(a+14+j*46,460,12,c)).join('')+heart(a+222,44)+T(a+40,92,68,d.k,c,F,'font-weight="700"')
+T(a+40,146,30,'TEMP °C',c,F,'font-weight="600"')+xs(a+40,164,40,d.t,c)+T(a+352,72,30,'USAGE %',c,F,'font-weight="600"')+xs(a+352,90,22,d.u,c)+T(a+352,262,30,d.pl+' '+d.pu,c,F,'font-weight="600"')+xs(a+352,280,d.k=='RAM'?19:22,d.p,c)+L(a+352,226,a+606,226,c,3,'stroke-dasharray="10 8"')}));

add('Boss Fight','Three bosses, three bars each',()=>{const sp=['01111110','11111111','10011001','10011001','11100111','01111110','01011010','01011010'];return R(0,0,1920,480,'#120c1c')+seq(6).map(w=>seq(25).map(q=>R(q*80-(w%2?40:0),w*80,78,78,'#1a1228',2)).join('')).join('')+each((d,x,i)=>{const a=x-320,c=['#ff4d6d','#4dd2ff','#ffd24d'][i],F='Pixelify Sans',title=['THE RENDERER','THE HOARDER','THE THINKER'][i];
return R(a+12,12,616,456,'#0b0712',0,`stroke="${c}" stroke-width="4"`)+R(a+20,20,600,440,'none',0,'stroke="#fff" stroke-width="2" opacity=".25"')
+sp.map((row,w)=>[...row].map((b,q)=>b=='1'?R(a+36+q*13,32+w*13,13,13,c):'').join('')).join('')+T(a+160,84,64,d.k,'#fff',F,'font-weight="700"')+T(a+160,120,28,title,c,F,'font-weight="500" data-bg="1"')
+S3(d).map(([l,v,u,f],j)=>{const y=180+j*94,bc=['#ff5a3c','#5aff8a','#c38aff'][j],n=Math.round(f*20);return T(a+36,y+10,30,l,'#fff',F,'font-weight="600"')+N(a+604,y+16,j==2&&d.k=='RAM'?50:58,v,j?u:'°C','#fff',F,end+' font-weight="700"',.5)+R(a+36,y+26,568,34,'#000',0,'stroke="#fff" stroke-width="3"')+seq(20).map(q=>q<n?R(a+42+q*27.9,y+32,24,22,bc):'').join('')}).join('')})});

add('Billiards','Every reading is painted on a pool ball',()=>`<defs>${rg('z89',[[0,'#1f8a4c'],[1,'#0c4a26']])}${['#e63946','#1d6fd6','#f2b01e'].map((c,j)=>rg('z89b'+j,[[0,'#ffffff'],[.25,c],[1,mix(c,'#000000',.55)]],'cx=".35" cy=".3" r=".8"')).join('')}</defs>`+R(0,0,1920,480,'url(#z89)')+grain(.2)+R(0,0,1920,26,'#5b3414')+R(0,454,1920,26,'#5b3414')+seq(13).map(j=>P(`M${j*160+80} 7l7 6l-7 6l-7 -6z`,'#e9d3a1')+P(`M${j*160+80} 461l7 6l-7 6l-7 -6z`,'#e9d3a1')).join('')+each((d,x,i)=>{const a=x-320,F='Teko';
return R(a+230,40,180,58,'#c9a227',8,'stroke="#5b3414" stroke-width="3"')+T(a+320,88,54,d.k,'#2a1a0c',F,mid+' font-weight="700" letter-spacing="6"')
+S3(d).map(([l,v,u],j)=>{const bx=a+112+j*208,by=254,lg4=(''+v).length>3;return `<ellipse cx="${bx+8}" cy="${by+100}" rx="84" ry="14" fill="#000" opacity=".35"/>`+C(bx,by,98,`url(#z89b${j})`)+C(bx,by,62,'#fffdf5')+T(bx,by+(lg4?22:28),lg4?64:84,v,'#111',F,mid+' font-weight="700"')+T(bx,by+176,30,l+'  '+(j?u:'°C'),'#fff',BC2,mid+' font-weight="700" letter-spacing="2"')}).join('')}));

add('Traffic Lights','Green, amber or red at a glance, by usage',()=>`<defs>${lg('z90',[[0,'#0a0f1e'],[1,'#1c2540']])}</defs>`+R(0,0,1920,480,'url(#z90)')+stars(90,80,200)+each((d,x,i)=>{const a=x-320,cx=a+120,lv=d.u>80?0:d.u>50?1:2,cs=['#ff3b30','#ffb300','#30d158'],c=cs[lv],F='Teko',msg=['MAXED OUT','WORKING','CRUISING'][lv];
return R(cx-8,400,16,80,'#2a2d33')+R(cx-78,14,156,400,'#15171c',30,'stroke="#3a3d44" stroke-width="5"')+seq(3).map(j=>{const cy=84+j*130,on=j==lv;return (on?C(cx,cy,90,cs[j],'opacity=".35" filter="url(#b30)"'):'')+C(cx,cy,52,on?cs[j]:mix(cs[j],'#15171c',.82),on?'filter="url(#g6)"':'')+P(`M${cx-60} ${cy-34}a64 64 0 0 1 120 0`,'none','#3a3d44',8)}).join('')
+T(a+240,82,84,d.k,'#fff',F,'font-weight="700" letter-spacing="3"')+R(a+420,36,196,50,c,8)+T(a+518,73,32,msg,'#111',F,mid+' font-weight="700" letter-spacing="2" data-bg="1"')
+rows(d,a+240,a+616,{f:F,lf:BC2,c:'#fff',m:c,w:600,lw:700,k:1.12,y:192,dy:124,ls:32,uc:c})}));

add('Nutrition Facts','The label on the back of the box',()=>seq(3).map(i=>R(i*640,0,640,480,['#e8452c','#2c8de8','#27a567'][i])).join('')+each((d,x,i)=>{const a=x-320,k='#111',F='Overpass',serv=['1 graphics card','4 sticks of memory','1 processor'][i];
return R(a+26,12,588,456,'#fff',4,`stroke="${k}" stroke-width="5"`)+T(a+44,78,66,d.k+' Facts',k,F,'font-weight="900"')+T(a+44,108,24,'Serving size: '+serv,k,F,'font-weight="700" data-bg="1"')+R(a+44,120,552,16,k)
+T(a+596,160,22,'Live reading',k,F,end+' font-weight="800" data-bg="1"')+L(a+44,170,a+596,170,k,2)
+S3(d).map(([l,v,u],j)=>{const y=244+j*92;return T(a+44,y-6,38,l,k,F,'font-weight="900"')+N(a+596,y,j==2&&d.k=='RAM'?70:82,v,j?u:'°C',k,F,end+' font-weight="900"',.45)+R(a+44,y+14,552,j==2?10:4,k)}).join('')}));

add('Retro Desktop','A 1990s desktop: grey windows and chunky progress bars',()=>{const bev=(x,y,w,h,up=1)=>R(x,y,w,h,'#c0c0c0')+P(`M${x} ${y+h}V${y}H${x+w}`,'none',up?'#fff':'#404040',4)+P(`M${x} ${y+h}H${x+w}V${y}`,'none',up?'#404040':'#fff',4);
return R(0,0,1920,480,'#008080')+each((d,x,i)=>{const a=x-320,F='Pixelify Sans',k='#000';
return R(a+26,22,600,444,'#000',0,'opacity=".3"')+bev(a+16,12,600,444)+R(a+24,20,584,44,'#000080')+T(a+36,53,32,d.k+'.exe','#fff',F,'font-weight="600"')+[0,1,2].map(j=>bev(a+484+j*40,25,34,34)+['',R(a+493,35+0,16,14,'none',0,'stroke="#000" stroke-width="3"').replace(a+493,a+493+40),''][j]).join('')+L(a+492,51,a+508,51,k,3)+L(a+573,34,a+589,50,k,3)+L(a+589,34,a+573,50,k,3)
+S3(d).map(([l,v,u,f],j)=>{const y=96+j*118,n=Math.round(f*14);return T(a+40,y+36,32,l,k,F,'font-weight="600"')+N(a+596,y+46,j==2&&d.k=='RAM'?54:64,v,j?u:'°C',k,F,end+' font-weight="700"',.5)+bev(a+40,y+58,556,44,0)+R(a+44,y+62,548,36,'#fff')+seq(n).map(q=>R(a+48+q*38.9,y+66,34,28,'#000080')).join('')}).join('')})});

const heat=t=>t<55?mix('#1466d6','#12a3a8',Math.max(0,(t-30)/25)):t<70?mix('#12a3a8','#f2a20c',(t-55)/15):mix('#f2a20c','#e0221a',Math.min(1,(t-70)/15));
add('Heatwave','Each third changes colour with its temperature: blue is cool, red is hot',()=>each((d,x,i)=>{const a=x-320,c=heat(d.t),dk=mix(c,'#000000',.5),F='Teko';
return `<clipPath id="z93${i}">${R(a,0,640,480,'#fff')}</clipPath>`+R(a,0,640,480,c)+R(a+2,2,636,476,'none',0,'stroke="#000" stroke-width="4" opacity=".4"')
+T(a+30,100,100,d.k,'#fff',F,'font-weight="700" letter-spacing="4"')+T(a+34,144,30,'TEMP','#fff',BC2,'font-weight="700" letter-spacing="3"')+N(a+24,436,256,d.t,'°C','#fff',F,'font-weight="700"',.3)
+R(a+372,24,244,432,dk,14,'opacity=".8"')+[['USAGE',d.u,'%'],[d.pl,d.p,d.pu]].map(([l,v,u],j)=>T(a+392,74+j*216,30,l,'#fff',BC2,'font-weight="700" letter-spacing="3"')+N(a+598,196+j*216,d.k=='RAM'&&j?92:j?108:128,v,u,'#fff',F,end+' font-weight="700"',.42)).join('')+R(a+392,212,204,10,'#000',5,'opacity=".4"')+R(a+392,212,204*d.u/100,10,'#fff',5)}));

add('Fish Tank','More fish swim in as usage rises',()=>R(0,0,1920,480,'#1b1d24')+each((d,x,i)=>{const a=x-320,r=rng(940+i),n=Math.round(d.u/8),F='Fredoka',c=['#ff7a59','#59d0ff','#ffd359'][i],fc=['#ff8c42','#ffd23f','#ff5d8f','#c9a0ff','#ffffff'];
const fish=(fx,fy,s,col,dir)=>G(`<ellipse cx="0" cy="0" rx="26" ry="15" fill="${col}"/>`+P('M-22 0l-22 -16v32z',col)+P('M-4 -14q10 -16 20 -2z',col)+C(12,-3,5,'#fff')+C(13,-3,2.5,'#111'),`transform="translate(${fx} ${fy}) scale(${dir*s} ${s})"`);
return `<defs>${lg('z94g'+i,[[0,'#3aa0d8'],[1,'#0b3a6b']])}</defs><clipPath id="z94${i}">${R(a+24,40,330,390,'#fff',8)}</clipPath>`+R(a+16,24,346,426,'#2a2d36',12)+G(R(a+24,40,330,390,`url(#z94g${i})`)+seq(5).map(j=>P(`M${a+50+j*66} 430q-20 -50 0 -90t0 -80`,'none','#2f9e5a',9,'stroke-linecap="round" opacity=".8"')).join('')
+seq(n).map(j=>fish(a+70+r()*240,84+r()*270,.8+r()*.7,fc[j%5],r()>.5?1:-1)).join('')+seq(12).map(()=>C(a+40+r()*300,60+r()*340,2+r()*5,'none','stroke="#fff" stroke-width="2" opacity=".5"')).join('')
+seq(31).map(j=>C(a+30+j*11,428-(j%3)*4,9,['#d9c7a0','#bfa878','#e8dcc0'][j%3])).join(''),`clip-path="url(#z94${i})"`)+R(a+16,24,346,18,'#111',8)+R(a+8,446,362,18,'#111',6)
+T(a+396,84,60,d.k,c,F,'font-weight="700"')+stack(d,a+396,{f:F,c:'#fff',m:c,w:700,lw:600,y:132,dy:110,k:.8,g:90})}));

add('Marquee','Now showing: bulbs around the sign light up with usage',()=>`<defs>${lg('z95',[[0,'#3a0a14'],[1,'#12040a']])}</defs>`+R(0,0,1920,480,'url(#z95)')+seq(32).map(j=>R(j*60,0,30,480,'#000',0,'opacity=".18"')).join('')+each((d,x,i)=>{const a=x-320,F='Staatliches',k='#151515',pts=[];
for(let q=0;q<16;q++)pts.push([a+40+q*37.3,112]);for(let q=1;q<9;q++)pts.push([a+600,112+q*38.5]);for(let q=15;q>=0;q--)pts.push([a+40+q*37.3,458]);for(let q=8;q>0;q--)pts.push([a+40,112+q*38.5]);const n=Math.round(pts.length*d.u/100);
return P(`M${a+120} 100Q${a+320} -30 ${a+520} 100Z`,'#c1121f','#ffd23f',5)+T(a+320,88,52,d.k,'#fff3b0','Bungee',mid+' filter="url(#g3)"')
+R(a+22,94,596,382,'#7a0c16',10,'stroke="#ffd23f" stroke-width="4"')+R(a+58,130,524,310,'#f7f3e3',4)+seq(3).map(j=>L(a+58,226+j*104,a+582,226+j*104,'#b9b4a0',3)).join('')
+pts.map(([p,q],j)=>C(p,q,10,j<n?'#ffe27a':'#4a0a12',j<n?'filter="url(#g3)"':'stroke="#9a6a14" stroke-width="2"')).join('')
+S3(d).map(([l,v,u],j)=>{const y=216+j*104;return T(a+78,y-8,44,l,k,F,'letter-spacing="3"')+N(a+564,y,j==2&&d.k=='RAM'?74:88,v,j?u:'°C','#b3121d',F,end,.5,k)}).join('')}));

add('Postage Stamps','Engraved stamps with perforated edges',()=>R(0,0,1920,480,'#2b2a33')+grain(.2)+each((d,x,i)=>{const a=x-320,c=['#8a1c2c','#0f5a5e','#7a4d08'][i],pa='#f2ead6',F='Fraunces';
return R(a+22,16,596,448,pa)+R(a+22,16,596,448,'none',0,'stroke="#2b2a33" stroke-width="16" stroke-dasharray="0 26.1" stroke-linecap="round"')
+R(a+52,46,536,388,'none',0,`stroke="${c}" stroke-width="5"`)+R(a+62,56,516,368,'none',0,`stroke="${c}" stroke-width="1.5"`)
+R(a+78,72,216,250,c)+seq(20).map(j=>L(a+78,72+j*12.5,a+294,72+j*12.5,pa,1,'opacity=".25"')).join('')+icon(i,a+186,196,pa,1)+T(a+186,386,70,d.k,c,F,mid+' font-weight="800" letter-spacing="6"')+T(a+186,416,20,'L3 DEBLOAT POST',c,BC2,mid+' font-weight="700" letter-spacing="3" data-bg="1"')
+stack(d,a+326,{f:F,lf:BC2,c:c,m:c,w:800,lw:700,y:104,dy:112,k:.78,g:90})}));

add('Character Sheet','Tabletop RPG sheet: three shields per hero',()=>{const r=rng(97);return R(0,0,1920,480,'#e6d3a3')+seq(260).map(()=>C(r()*1920,r()*480,2+r()*7,'#d6c08a','opacity=".5"')).join('')+each((d,x,i)=>{const a=x-320,k='#2a1a0c',c=['#8a1c13','#1d3f8a','#2d6a2f'][i],cls=['Battle Mage of Frames','Keeper of Memory','Thinker of Threads'][i],F='Pirata One';
return R(a+16,14,608,452,'none',6,`stroke="${k}" stroke-width="4"`)+R(a+24,22,592,436,'none',4,`stroke="${k}" stroke-width="1.5"`)
+P(`M${a+60} 40h520l-24 32l24 32h-520l24 -32z`,c)+T(a+320,92,60,d.k,'#f6e6b8',F,mid+' letter-spacing="8"')+T(a+320,140,26,cls,k,'MedievalSharp',mid+' data-bg="1"')
+S3(d).map(([l,v,u],j)=>{const sx=a+122+j*198;return P(`M${sx-86} 160h172v120q0 90 -86 130q-86 -40 -86 -130z`,'#f6ecd0',k,4)+P(`M${sx-74} 172h148v108q0 78 -74 114q-74 -36 -74 -114z`,'none',c,2)+T(sx,206,24,l,c,'MedievalSharp',mid)+T(sx,296,j==2&&i==1?70:92,v,k,F,mid)+T(sx,344,34,j?u:'°C',c,F,mid)}).join('')
+R(a+50,428,540,16,'#f6ecd0',8,`stroke="${k}" stroke-width="2"`)+R(a+52,430,536*d.u/100,12,c,6)})});

add('Fireworks','Bigger bursts for busier parts',()=>`<defs>${lg('z98',[[0,'#05061a'],[1,'#141a3c']])}</defs>`+R(0,0,1920,480,'url(#z98)')+stars(98,120,300)+seq(48).map(j=>{const h=40+((j*53)%90);return R(j*40,480-h,38,h,'#080a18')+seq(3).map(q=>R(j*40+8+q*10,480-h+10+((j*7+q*13)%4)*14,4,6,'#ffd97a','opacity=".5"')).join('')}).join('')+each((d,x,i)=>{const a=x-320,c=['#ff5a7a','#5ad1ff','#ffd95a'][i],r=rng(980+i),R1=50+d.u*1.25;
const burst=(bx,by,rad,n,col)=>G(seq(n).map(j=>{const an=j*360/n+r()*8,[p,q]=pol(bx,by,rad*(.25+r()*.1),an),[u,v]=pol(bx,by,rad*(.85+r()*.15),an);return L(p,q,u,v,col,3,'stroke-linecap="round"')+C(u,v,4,'#fff')}).join('')+C(bx,by,rad*.12,'#fff'),'filter="url(#g3)"');
return L(a+170,470,a+170,220,'#fff',2,'opacity=".25" stroke-dasharray="3 9"')+burst(a+170,190,R1,Math.round(10+d.u/4),c)+(d.u>50?burst(a+70,340,R1*.4,12,'#fff'):'')+(d.u>75?burst(a+290,330,R1*.45,14,'#c38aff'):'')
+T(a+372,84,58,d.k,c,'Righteous')+stack(d,a+372,{f:Tk,lf:BC2,c:'#fff',m:c,w:600,lw:600,y:130,dy:112,k:.92,g:92})}));

add('Freight Train','One train, three cars: the coal pile is usage',()=>`<defs>${lg('z99',[[0,'#f6a55a'],[.6,'#f9d48a'],[1,'#fbe9c0']])}</defs>`+R(0,0,1920,480,'url(#z99)')+C(1500,90,60,'#fff3d0','opacity=".8"')+P('M0 330Q300 220 620 320T1250 300T1920 320V480H0Z','#c98a5a')+P('M0 380Q400 320 900 372T1920 360V480H0Z','#8a5a3a')+R(0,440,1920,40,'#3a2a20')+R(0,436,1920,6,'#9aa0a8')+seq(64).map(j=>R(j*30+6,446,14,10,'#5a4030')).join('')
+each((d,x,i)=>{const a=x-320,c=['#b3261e','#1d5fa8','#2d7a3e'][i],h=10+d.u*.62,r=rng(990+i);
return (i<2?R(a+606,360,68,12,'#22252b',4):'')+P(`M${a+60} 132Q${a+320} ${132-h*2} ${a+580} 132Z`,'#2a2a2e')+seq(Math.round(d.u/3)).map(()=>{const px=a+100+r()*440,t=(px-a-60)/520,tp=132-h*2*2*t*(1-t);return C(px,132-r()*(132-tp)*.8,6+r()*5,r()>.5?'#3a3a40':'#1c1c20')}).join('')
+R(a+30,128,580,270,c,8)+seq(11).map(j=>L(a+58+j*52.4,136,a+58+j*52.4,390,'#000',3,'opacity=".18"')).join('')+R(a+30,128,580,16,'#000',0,'opacity=".25"')+R(a+30,382,580,16,'#000',0,'opacity=".25"')
+R(a+52,156,536,214,'#f6efdc',6)+T(a+72,232,74,d.k,c,'Black Ops One')+T(a+72,270,24,'CARGO '+d.u+'%','#3a2a20',BC2,'font-weight="700" letter-spacing="2" data-bg="1"')+R(a+72,286,160,14,'#d9cfb6',7)+R(a+72,286,160*d.u/100,14,c,7)
+S3(d).map(([l,v,u],j)=>T(a+270,212+j*66,24,l,'#3a2a20',BC2,'font-weight="700" letter-spacing="2"')+N(a+572,224+j*66,j==2&&d.k=='RAM'?56:66,v,j?u:'°C','#22252b',Tk,end+' font-weight="700"',.5)).join('')
+[a+130,a+220,a+420,a+510].map(q=>C(q,418,24,'#22252b')+C(q,418,10,'#9aa0a8')).join('')}));

add('Pufferfish','The fish puffs up as usage rises. Poor thing.',()=>`<defs>${lg('z100',[[0,'#2a9fc4'],[1,'#0b3a6b']])}</defs>`+R(0,0,1920,480,'url(#z100)')+seq(9).map(j=>P(`M${j*240-60} 0l120 480h60l-120 -480z`,'#fff','none',0,'opacity=".06"')).join('')+P('M0 452Q480 424 960 448T1920 442V480H0Z','#e8d6a0')+each((d,x,i)=>{const a=x-320,cx=a+204,cy=240,rad=62+d.u*1.2,c=['#ff9a5a','#8fd65a','#ffd35a'][i],dk=['#a3440f','#3a7514','#a37a0f'][i],F='Fredoka',r=rng(1000+i),puff=d.u>50;
return seq(8).map(()=>C(a+20+r()*330,30+r()*400,3+r()*7,'none','stroke="#fff" stroke-width="2" opacity=".5"')).join('')
+(puff?seq(20).map(j=>{const[p,q]=pol(cx,cy,rad-4,j*18),[u,v]=pol(cx,cy,rad+18,j*18);return L(p,q,u,v,dk,6,'stroke-linecap="round"')}).join(''):'')
+P(`M${cx-rad+6} ${cy}l-44 -30v60z`,dk)+C(cx,cy,rad,c,`stroke="${dk}" stroke-width="5"`)+`<ellipse cx="${cx}" cy="${cy+rad*.4}" rx="${rad*.7}" ry="${rad*.45}" fill="#fff8e0" opacity=".85"/>`
+[-1,1].map(s=>C(cx+s*rad*.38+rad*.1,cy-rad*.28,rad*.2,'#fff')+C(cx+s*rad*.38+rad*.14,cy-rad*.28,rad*.1,'#111')).join('')+(puff?C(cx+rad*.1,cy+rad*.1,rad*.09,'#111'):P(`M${cx-6} ${cy+rad*.1}q${rad*.12} ${rad*.14} ${rad*.24} 0`,'none','#111',4,'stroke-linecap="round"'))
+T(cx+rad*.06,cy+rad*.62,Math.max(24,rad*.3),d.u+'%',dk,F,mid+' font-weight="700" data-bg="1"')
+T(a+404,84,60,d.k,'#fff',F,'font-weight="700"')+stack(d,a+404,{f:F,c:'#fff',m:'#bfefff',w:700,lw:700,y:132,dy:110,k:.8,g:90})}));
