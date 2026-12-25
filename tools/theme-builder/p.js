// kit for mockups 101+
let CAT='';
const Q=(name,note,an,f)=>M.push({name,note,f,an,cat:CAT});
const W=1920,H=480;
const bg=(c,e='')=>R(0,0,W,H,c,0,e);
const hs=(h,s,l,a=1)=>`hsla(${h},${s}%,${l}%,${a})`;
const df=s=>`<defs>${s}</defs>`;
const ea=f=>D.map((d,i)=>f(d,i*640,i)).join('');
const E=(cx,cy,rx,ry,f,e='')=>`<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="${f}" ${e}/>`;
const pt=(id,w,h,c,e='')=>`<pattern id="${id}" width="${w}" height="${h}" patternUnits="userSpaceOnUse" ${e}>${c}</pattern>`;
const cp=(id,c)=>`<clipPath id="${id}">${c}</clipPath>`;
// animation (SMIL)
const av=(n,v,d,e='')=>`<animate attributeName="${n}" values="${v}" dur="${d}s" repeatCount="indefinite" ${e}/>`;
const at=(t,v,d,e='')=>`<animateTransform attributeName="transform" type="${t}" values="${v}" dur="${d}s" repeatCount="indefinite" ${e}/>`;
const anim=(el,...k)=>{const s=k.join('');return /\/>$/.test(el)?el.replace(/\s*\/>$/,'>'+s+'</'+el.match(/^<(\w+)/)[1]+'>'):el.replace(/<\/(\w+)>$/,s+'</$1>')};
const ga=(c,...k)=>`<g>${c}${k.join('')}</g>`;
const spin=(c,cx,cy,d,r=1)=>ga(c,at('rotate',`0 ${cx} ${cy};${360*r} ${cx} ${cy}`,d));
const bob=(c,dy,d,dx=0,b=0)=>ga(c,at('translate',`0 0;${dx} ${dy};0 0`,d,`calcMode="spline" keySplines=".4 0 .6 1;.4 0 .6 1" begin="-${b}s"`));
const slide=(c,dx,dy,d,b=0)=>ga(c,at('translate',`0 0;${dx} ${dy}`,d,`begin="-${b}s"`));
const pul=(el,lo,hi,d,b=0)=>anim(el,av('opacity',`${hi};${lo};${hi}`,d,`begin="-${b}s"`));
// throb: c drawn around 0,0, scaled about (cx,cy)
const thr=(c,cx,cy,s0,s1,d,b=0)=>`<g transform="translate(${cx} ${cy})">${ga(c,at('scale',`${s0};${s1};${s0}`,d,`begin="-${b}s"`))}</g>`;
// stat blocks
const cst=(d,cx,o)=>S3(d).map(([l,v,u],j)=>{const y=(o.y||108)+j*(o.dy||130),k=o.k||1;return T(cx,y,o.ls||24,l,o.m,o.lf||o.f,mid+' '+st(o,0)+' letter-spacing="2"')+N(cx,y+(o.g||80)*k,(j==2&&d.k=='RAM'?80:92)*k,v,j?u:'°C',o.c,o.f,mid+' '+st(o),.42,o.uc)}).join('');
const hero=(d,a,o)=>{const s=S3(d),h=o.h||0,r=[0,1,2].filter(j=>j!=h),k=o.k||1,lf=o.lf||o.f,x=a+(o.x||36);
return (o.nn?'':T(x,o.y0||78,o.ns||46,d.k,o.a||o.c,o.nf||lf,st(o)+' letter-spacing="3"'))+T(a+604,o.y0||78,26,s[h][0],o.m,lf,end+' '+st(o,0)+' letter-spacing="2"')
+N(x-6,o.yh||296,230*k,s[h][1],h?s[h][2]:'°C',o.c,o.f,st(o),.3,o.uc)
+r.map((j,q)=>{const X=x+q*(o.gx||290);return T(X,o.yl||372,24,s[j][0],o.m,lf,st(o,0)+' letter-spacing="2"')+N(X-2,o.yv||444,(j==2&&d.k=='RAM'?62:72)*(o.k2||1),s[j][1],j?s[j][2]:'°C',o.c2||o.c,o.f2||o.f,st(o),.45,o.uc)}).join('')};
// meters
const bar=(x,y,w,h,f,c,t='rgba(255,255,255,.15)',rx=h/2)=>R(x,y,w,h,t,rx)+R(x,y,Math.max(h,w*f),h,c,rx);
const segs=(x,y,n,f,w,h,g,c,t,rx=2,e='')=>seq(n).map(j=>R(x+j*(w+g),y,w,h,j<Math.round(n*f)?c:t,rx,j<Math.round(n*f)?e:'')).join('');
const vsegs=(x,y,n,f,w,h,g,c,t,rx=2,e='')=>seq(n).map(j=>R(x,y-j*(h+g),w,h,j<Math.round(n*f)?c:t,rx,j<Math.round(n*f)?e:'')).join('');
const ring=(cx,cy,r,f,c,t,w,e='')=>C(cx,cy,r,'none',`stroke="${t}" stroke-width="${w}"`)+A(cx,cy,r,0,360*f,c,w,'stroke-linecap="round" '+e);
// aliens
const eyes=(s,c='#0b0b0b',bl=0,b=0)=>[-1,1].map(q=>anim(E(q*s*.36,s*.1,s*.25,s*.37,c,`transform="rotate(${q*-26} ${q*s*.36} ${s*.1})"`),bl?av('ry',`${s*.37};${s*.37};${s*.03};${s*.37}`,bl,`keyTimes="0;.92;.96;1" begin="-${b}s"`):'')+C(q*s*.3,-s*.04,s*.055,'#fff','opacity=".85"')).join('');
const headp=s=>`M0 ${-s}C${s*.98} ${-s} ${s*.92} ${s*.1} ${s*.34} ${s*.76}Q0 ${s*1.08} ${-s*.34} ${s*.76}C${-s*.92} ${s*.1} ${-s*.98} ${-s} 0 ${-s}Z`;
const grey=(cx,cy,s,c='#9aa39a',o={})=>G(P(headp(s),c,o.sc||'none',o.sw||0)+eyes(s,o.ec||'#0b0b0b',o.bl,o.b)+P(`M${-s*.09} ${s*.6}Q0 ${s*.65} ${s*.09} ${s*.6}`,'none','#000',s*.035,'opacity=".45" stroke-linecap="round"'),`transform="translate(${cx} ${cy}) rotate(${o.r||0})"`);
const beanp=s=>`M0 ${-s}C${s*.86} ${-s} ${s*.92} ${-s*.1} ${s*.7} ${s*.5}C${s*.52} ${s*1.02} ${-s*.52} ${s*1.02} ${-s*.7} ${s*.5}C${-s*.92} ${-s*.1} ${-s*.86} ${-s} 0 ${-s}Z`;
const soy=(cx,cy,s,c='#e8d59c',o={})=>G(P(beanp(s),c,o.sc||'none',o.sw||0)+(o.flat?'':E(-s*.34,-s*.46,s*.12,s*.3,'#fff','opacity=".3" transform="rotate(24)"'))+(o.sl?[-1,1].map(q=>P(`M${q*s*.31-s*.2} ${-s*.04}q${s*.2} ${s*.14} ${s*.4} 0`,'none','#6b5a2a',s*.06,'stroke-linecap="round"')).join(''):G(eyes(s*.86,o.ec||'#0b0b0b',o.bl,o.b),`transform="translate(0 ${-s*.12})"`))+(o.mo?E(0,s*.56,s*.16,s*.16*o.mo,'#3a2410'):P(`M${-s*.12} ${s*.56}Q0 ${s*(.56+(o.sm==null?.1:o.sm))} ${s*.12} ${s*.56}`,'none',o.hc||'#7a5a2a',s*.055,'stroke-linecap="round"'))+(o.sp?P(`M0 ${-s}Q${s*.04} ${-s*1.3} ${s*.28} ${-s*1.4}`,'none','#5aa02c',s*.07,'stroke-linecap="round"')+E(s*.42,-s*1.46,s*.2,s*.1,'#6cc03a',`transform="rotate(-25 ${s*.42} ${-s*1.46})"`):''),`transform="translate(${cx} ${cy}) rotate(${o.r||0})"`);
const pod=(x,y,n,r,f,c='#b5e86a',t='#3d6a1e',pc='#5e9e2e')=>{const xe=x+(n-1)*r*1.7;return L(x-r*.1,y,xe+r*.1,y,pc,r*2.7,'stroke-linecap="round"')+P(`M${xe+r*1.1} ${y-r*.5}q${r*1.5} ${-r*.2} ${r*1.9} ${-r*1.1}q${-r*.1} ${r*1.5} ${-r*1.7} ${r*1.8}z`,pc)+L(x-r*1.3,y,x-r*2.2,y+r*.5,'#4a7d22',r*.3,'stroke-linecap="round"')+seq(n).map(j=>C(x+j*r*1.7,y,r,j<Math.round(n*f)?c:t)+C(x+j*r*1.7-r*.3,y-r*.3,r*.2,'#fff',`opacity="${j<Math.round(n*f)?.55:.1}"`)).join('')};
const ufo=(cx,cy,s,c='#b8c0cc',dc='#7fe3ff',o={})=>{const n=o.n||5;return G(E(0,-s*.2,s*.42,s*.4,dc,'opacity=".9"')+E(0,0,s,s*.3,c)+E(0,s*.08,s*.74,s*.13,'#000','opacity=".2"')+seq(n).map(j=>C(-s*.7+j*s*1.4/(n-1),s*.03,s*.075,o.l==null||j<Math.round(n*o.l)?o.lc||'#ffe14d':'#3a3f48')).join(''),`transform="translate(${cx} ${cy})"`)};
// matrix rain
const GLY='ｱｲｳｴｵｶｷｸｹｺｻｼｽｾｿﾀﾁﾂﾃﾄﾅﾆﾇﾈﾉﾊﾋﾌﾍﾎﾏﾐﾑﾒﾓﾔﾕﾖﾗﾘﾙﾚﾛﾜﾝ0123456789Z:.=*+-¦|';
const rain=(seed,o={})=>{const r=rng(seed),s=o.s||22,c=o.c||'#00ff66',hd=o.h||'#e6fff0',x1=o.x1||W;let out='';
for(let x=(o.x0||0)+s/2;x<x1;x+=s*(o.gap||1)){if(r()<(o.skip==null?.12:o.skip))continue;const n=7+(r()*17|0),ym=o.ymax||H,y0=((r()*(ym+n*s))|0)-n*s,dur=(3+r()*7).toFixed(1),b=(r()*10).toFixed(1);
const t=`<text font-size="${s}" font-family="'DotGothic16','MS Gothic',monospace" text-anchor="middle">`+seq(n).map(j=>`<tspan x="${x}" y="${j*s}" fill="${j==n-1?hd:c}" fill-opacity="${j==n-1?1:(.06+.85*j/n).toFixed(2)}">${GLY[r()*GLY.length|0]}</tspan>`).join('')+'</text>';
out+=o.an===0?`<g transform="translate(0 ${y0})">${t}</g>`:`<g>${t}${at('translate',`0 ${-n*s};0 ${ym+s}`,dur,`begin="-${b}s"`)}</g>`}
return G(out,`data-bg="1" opacity="${o.o||1}"`)};
// twinkling stars
const tw=(s,n,h=H,c='#fff')=>{const r=rng(s);return G(seq(n).map(()=>{const e=C((r()*W)|0,(r()*h)|0,(r()*1.8+.4).toFixed(1),c,`opacity="${(.3+r()*.7).toFixed(2)}"`);return r()<.45?anim(e,av('opacity','1;.1;1',(1.5+r()*3).toFixed(1),`begin="-${(r()*3).toFixed(1)}s"`)):e}).join(''),'data-bg="1"')};
const cl=(id,x,y,w,h)=>df(cp(id,R(x,y,w,h,'#000')));
