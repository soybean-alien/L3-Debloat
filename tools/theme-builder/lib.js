const D=[{k:'GPU',t:67,u:84,p:'286',pu:'W',pl:'POWER',pf:.72},{k:'RAM',t:42,u:61,p:'39.0',pu:'GB',pl:'IN USE',pf:.61},{k:'CPU',t:72,u:38,p:'118',pu:'W',pl:'POWER',pf:.55}];
const X=[320,960,1600]; const M=[];
const each=f=>D.map((d,i)=>f(d,X[i],i)).join('');
const T=(x,y,s,t,f,font,e='')=>`<text x="${x}" y="${y}" font-size="${s}" fill="${f}" font-family="'${font}'" ${e}>${t}</text>`;
const mid='text-anchor="middle"',end='text-anchor="end"';
// number with a smaller unit
const N=(x,y,s,v,u,f,font,e='',k=.45,uf)=>T(x,y,s,`${v}<tspan font-size="${s*k}" dx="${s*.05}" ${uf?`fill="${uf}"`:''}>${u}</tspan>`,f,font,e);
const R=(x,y,w,h,f,rx=0,e='')=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${f}" rx="${rx}" ${e}/>`;
const C=(x,y,r,f,e='')=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${f}" ${e}/>`;
const L=(x1,y1,x2,y2,s,w=2,e='')=>`<line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="${s}" stroke-width="${w}" ${e}/>`;
const P=(d,f='none',s='none',w=0,e='')=>`<path d="${d}" fill="${f}" stroke="${s}" stroke-width="${w}" ${e}/>`;
const G=(c,e='')=>`<g ${e}>${c}</g>`;
const pol=(cx,cy,r,a)=>[cx+r*Math.sin(a*Math.PI/180),cy-r*Math.cos(a*Math.PI/180)];
const A=(cx,cy,r,a0,a1,s,w,e='')=>{if(a1-a0>=360)a1=a0+359.9;const[p,q]=pol(cx,cy,r,a0),[u,v]=pol(cx,cy,r,a1);return P(`M${p} ${q}A${r} ${r} 0 ${a1-a0>180?1:0} 1 ${u} ${v}`,'none',s,w,e)};
const tick=(cx,cy,r0,r1,a,s,w)=>{const[p,q]=pol(cx,cy,r0,a),[u,v]=pol(cx,cy,r1,a);return L(p,q,u,v,s,w)};
const rng=s=>()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const seq=n=>[...Array(n).keys()];
const lg=(id,stops,v=1)=>`<linearGradient id="${id}" x1="0" y1="0" x2="${v?0:1}" y2="${v?1:0}">${stops.map(([o,c,a=1])=>`<stop offset="${o}" stop-color="${c}" stop-opacity="${a}"/>`).join('')}</linearGradient>`;
const rg=(id,stops,e='')=>`<radialGradient id="${id}" ${e}>${stops.map(([o,c,a=1])=>`<stop offset="${o}" stop-color="${c}" stop-opacity="${a}"/>`).join('')}</radialGradient>`;
const hist=(seed,u,n=60)=>{const r=rng(seed);let v=u*.7;const a=seq(n).map(i=>{v+=(r()-.5)*22+(u-v)*.13;return Math.max(4,Math.min(97,v))});a[n-1]=u;return a};
const add=(name,note,f)=>M.push({name,note,f});
const DEFS=`<svg width="0" height="0" style="position:absolute"><defs>${[3,6,12,24].map(s=>`<filter id="g${s}" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="${s}" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>`).join('')}
${[2,8,30,70].map(s=>`<filter id="b${s}" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="${s}"/></filter>`).join('')}
<filter id="grain" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".8" numOctaves="2"/><feColorMatrix values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  .5 0 0 0 -.15"/></filter>
<filter id="sh"><feDropShadow dx="0" dy="4" stdDeviation="5" flood-color="#000" flood-opacity=".55"/></filter></defs></svg>`;
const grain=(o=.3)=>R(0,0,1920,480,'#000',0,`filter="url(#grain)" opacity="${o}"`);
// shared arrangements. o: f font, lf label font, c colour, m muted, a accent, w weight, k size factor
const st=(o,b=1)=>`font-weight="${b?o.w||700:o.lw||600}"`;
const big=(d,x,o)=>{const p=o.pad||0,a=x-288+p,b=x+288-p,k=o.k||1,lf=o.lf||o.f,y=o.y0||80;return T(a,y,o.ks||52,d.k,o.a||o.c,lf,st(o)+' letter-spacing="3"')+T(a+(o.tx||176),y,30,'TEMP',o.m,lf,st(o,0))+T(a-4,330,236*k,d.t+'°',o.c,o.f,st(o))+T(b,y,30,'USAGE',o.m,lf,end+st(o,0))+N(b,190,110*k,d.u,'%',o.c,o.f,end+st(o),.45)+T(b,246,30,d.pl,o.m,lf,end+st(o,0))+N(b,346,(d.k=='RAM'?94:110)*k,d.p,d.pu,o.c,o.f,end+st(o),.4)+R(a,392,b-a,24,o.t||'rgba(255,255,255,.2)',12)+R(a,392,(b-a)*d.u/100,24,o.a||o.c,12)};
const row=(d,x,o)=>{const k=o.k||1,lf=o.lf||o.f,y=o.y||420;return[['TEMP',d.t,'°',-196],['USAGE',d.u,'%',-14],[d.pl,d.p,d.pu,192]].map(([l,v,u,q],j)=>T(x+q,y-(o.g||112)*k,o.ls||28,l,o.m,lf,mid+st(o,0))+(j?N(x+q,y,(j==2?(d.k=='RAM'?80:96):116)*k,v,u,o.c,o.f,mid+st(o),.45):T(x+q+10,y,116*k,v+u,o.c,o.f,mid+st(o)))).join('')};
const rows=(d,x0,x1,o)=>[['TEMP',d.t,'°C'],['USAGE',d.u,'%'],[d.pl,d.p,d.pu]].map(([l,v,u],j)=>{const y=(o.y||150)+j*(o.dy||122),k=o.k||1;return T(x0,y-8,o.ls||32,l,o.m,o.lf||o.f,st(o,0))+N(x1,y,108*k,v,u,o.c,o.f,end+st(o),.42,o.uc)}).join('');
