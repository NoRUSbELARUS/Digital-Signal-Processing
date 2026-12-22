require('./correlation.js');const C=globalThis.Corr,assert=require('node:assert/strict');let checks=0;
function near(a,b,tol=1e-8){assert.ok(Math.abs(a-b)<=tol,`${a} != ${b}`);checks++;}
function directAuto(src){const w=src.width,h=src.height,a=C.gray(src),mean=a.reduce((s,v)=>s+v,0)/a.length;for(let i=0;i<a.length;i++)a[i]-=mean;const E=a.reduce((s,v)=>s+v*v,0),classic=[],normalized=[];
  for(let dy=1-h;dy<h;dy++)for(let dx=1-w;dx<w;dx++){let sum=0,sa=0,sb=0,qa=0,qb=0,n=0;for(let y=0;y<h;y++)for(let x=0;x<w;x++)if(x+dx>=0&&x+dx<w&&y+dy>=0&&y+dy<h){const u=a[y*w+x],v=a[(y+dy)*w+x+dx];sum+=u*v;sa+=u;sb+=v;qa+=u*u;qb+=v*v;n++;}classic.push(sum/E);const va=qa-sa*sa/n,vb=qb-sb*sb/n;normalized.push(va>1e-8*n&&vb>1e-8*n?(sum-sa*sb/n)/Math.sqrt(va*vb):NaN);}return {classic,normalized};}
function naiveMatch(src,t){const a=C.gray(src),b=C.gray(t),out=[];for(let y=0;y<=src.height-t.height;y++)for(let x=0;x<=src.width-t.width;x++){let sa=0,sb=0;for(let j=0;j<t.height;j++)for(let i=0;i<t.width;i++){sa+=a[(y+j)*src.width+x+i];sb+=b[j*t.width+i];}sa/=b.length;sb/=b.length;let dot=0,va=0,vb=0;for(let j=0;j<t.height;j++)for(let i=0;i<t.width;i++){const u=a[(y+j)*src.width+x+i]-sa,v=b[j*t.width+i]-sb;dot+=u*v;va+=u*u;vb+=v*v;}out.push(va>1e-8*b.length&&vb>1e-8*b.length?dot/Math.sqrt(va*vb):NaN);}return out;}
for(const[w,h]of [[7,5],[8,8],[1,7],[7,1],[11,6]]){const src=C.demo('unique',w,h),fast=C.autocorrelation(src,0),slow=directAuto(src);for(let i=0;i<fast.classic.length;i++){near(fast.classic[i],slow.classic[i]);if(Number.isFinite(slow.normalized[i]))near(fast.normalized[i],slow.normalized[i],1e-7);else{assert.ok(Number.isNaN(fast.normalized[i]));checks++;}near(fast.classic[i],fast.classic[fast.classic.length-1-i]);}near(fast.classic[(h-1)*fast.width+w-1],1);}
const src=C.demo('unique',31,23),t=C.crop(src,9,6,7,5),m=C.match(src,t);near(m.best.x,9);near(m.best.y,6);near(m.best.score,1);near(m.ties,1);
const naive=naiveMatch(src,t);for(let i=0;i<naive.length;i++){if(Number.isFinite(naive[i]))near(m.map[i],naive[i]);else{assert.ok(Number.isNaN(m.map[i]));checks++;}}
// Яркостное аффинное преобразование без клиппинга и округления.
const field=C.image(12,9),random=C.rng(7);for(let i=0;i<field.data.length;i+=4){const v=20+Math.floor(random()*90);field.data[i]=field.data[i+1]=field.data[i+2]=v;field.data[i+3]=255;}
const t0=C.crop(field,4,3,4,3),affine=C.match(field,C.alter(t0,2,10));near(affine.best.x,4);near(affine.best.y,3);near(affine.best.score,1);
const negative=C.match(t0,C.alter(t0,-1,255));near(negative.best.score,-1);
assert.equal(C.match(src,C.demo('constant',3,3)).best,null);checks++;assert.equal(C.autocorrelation(C.demo('constant',5,4)).reason.length>0,true);checks++;
const same=C.match(src,src);near(same.width,1);near(same.height,1);near(same.best.score,1);assert.throws(()=>C.match(t,src));checks++;
const repeated=C.demo('tiles',96,64),auto=C.autocorrelation(repeated,.35),ps=C.peaks(auto,96,64,{threshold:.999,minLag:8,minOverlap:.35});
assert.ok(ps.some(p=>p.dx===24&&p.dy===0));checks++;assert.ok(ps.some(p=>p.dx===0&&p.dy===16));checks++;
near(auto.normalized[(64-1)*auto.width+96-1+24],1);near(auto.classic[(64-1)*auto.width+96-1+24],.75);
const repeatedMatch=C.match(repeated,C.crop(repeated,5,7,24,20));assert.ok(repeatedMatch.ties>1);checks++;near(repeatedMatch.best.score,1);
// Малое перекрытие маскируется только на нормированной карте.
assert.ok(Number.isNaN(auto.normalized[0]));checks++;assert.ok(Number.isFinite(auto.classic[0]));checks++;
// Собственное FFT проверяем по прямому ДПФ комплексных данных.
for(const n of [1,2,8,32]){const re=Float64Array.from({length:n},(_,i)=>Math.sin(i*.7)),im=Float64Array.from({length:n},(_,i)=>Math.cos(i*.3)),r=Float64Array.from(re),v=Float64Array.from(im);C.fft(r,v);for(let k=0;k<n;k++){let sr=0,si=0;for(let j=0;j<n;j++){const a=-2*Math.PI*k*j/n;sr+=re[j]*Math.cos(a)-im[j]*Math.sin(a);si+=re[j]*Math.sin(a)+im[j]*Math.cos(a);}near(r[k],sr);near(v[k],si);}C.fft(r,v,true);for(let i=0;i<n;i++){near(r[i],re[i]);near(v[i],im[i]);}}
const before=Array.from(src.data);C.match(src,t);C.autocorrelation(src);assert.deepEqual(Array.from(src.data),before);checks++;
console.log(`PASS: ${checks} checks — ZNCC/direct oracle, affine invariance, degenerate cases, linear autocorrelation/direct oracle, FFT/DFT, periodicity, overlap and immutable input.`);
