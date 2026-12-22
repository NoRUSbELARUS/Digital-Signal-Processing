/* Собственная реализация корреляции, FFT и подготовки изображений. */
(function(root){
  'use strict';
  function image(width,height){return {width,height,data:new Uint8ClampedArray(width*height*4)};}
  function rng(seed){let s=seed>>>0;return ()=>{s=(Math.imul(s,1664525)+1013904223)>>>0;return s/4294967296;};}
  function gray(src){const out=new Float64Array(src.width*src.height);for(let i=0;i<out.length;i++)out[i]=.2126*src.data[i*4]+.7152*src.data[i*4+1]+.0722*src.data[i*4+2];return out;}
  function demo(type='unique',w=192,h=128){
    const out=image(w,h),random=rng(42),tile=new Float64Array(24*16);
    for(let i=0;i<tile.length;i++)tile[i]=35+190*random();
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
      let rgb;
      if(type==='tiles'){const q=tile[(y%16)*24+x%24];rgb=[q,q*.8,255-q*.6];}
      else if(type==='stripes'){const q=x%24<12?45:215;rgb=[q,q,q];}
      else if(type==='constant')rgb=[120,120,120];
      else {const u=x/w,v=y/h,jitter=12*(random()-.5);rgb=[35+95*u+jitter,45+100*v+jitter,75+60*u+jitter];
        if(u>.12&&u<.4&&v>.18&&v<.68)rgb=[210+jitter,85+jitter,50+jitter];
        if((u-.7)**2+((v-.4)*h/w)**2<.12**2)rgb=[35+jitter,195+jitter,155+jitter];
        if(u>.52&&u<.9&&v>.74&&v<.89){const q=Math.floor(x/3)%2?225:30;rgb=[q,q,q];}
        if(Math.abs(y-(h*.85-x*.42))<1.3)rgb=[245,245,245];}
      const i=(y*w+x)*4;for(let c=0;c<3;c++)out.data[i+c]=Math.round(rgb[c]);out.data[i+3]=255;
    }return out;
  }
  function crop(src,x,y,w,h){if(x<0||y<0||w<1||h<1||x+w>src.width||y+h>src.height)throw new Error('Фрагмент выходит за изображение');const out=image(w,h);for(let j=0;j<h;j++)for(let i=0;i<w;i++)for(let c=0;c<4;c++)out.data[(j*w+i)*4+c]=src.data[((y+j)*src.width+x+i)*4+c];return out;}
  function alter(src,gain=1,offset=0,noise=0,seed=123){const out=image(src.width,src.height),random=rng(seed);for(let i=0;i<src.data.length;i+=4){for(let c=0;c<3;c++)out.data[i+c]=Math.round(gain*src.data[i+c]+offset+noise*(2*random()-1));out.data[i+3]=255;}return out;}
  function integral(a,w,h){const sums=new Float64Array((w+1)*(h+1)),squares=new Float64Array(sums.length);for(let y=0;y<h;y++){let s=0,q=0;for(let x=0;x<w;x++){const v=a[y*w+x];s+=v;q+=v*v;const p=(y+1)*(w+1)+x+1;sums[p]=s+sums[p-w-1];squares[p]=q+squares[p-w-1];}}return {sums,squares,stride:w+1};}
  function rect(a,stride,x,y,w,h){return a[(y+h)*stride+x+w]-a[y*stride+x+w]-a[(y+h)*stride+x]+a[y*stride+x];}
  function bounded(v){return Math.max(-1,Math.min(1,v));}
  function match(src,template){
    const W=src.width,H=src.height,w=template.width,h=template.height;
    if(w>W||h>H)throw new Error('Фрагмент должен помещаться в исходное изображение');
    const a=gray(src),t=gray(template),n=w*h,I=integral(a,W,H),mw=W-w+1,mh=H-h+1,map=new Float64Array(mw*mh);map.fill(NaN);
    let mean=0;for(const v of t)mean+=v;mean/=n;let energy=0;
    for(let i=0;i<n;i++){t[i]-=mean;energy+=t[i]*t[i];}
    if(energy<1e-8*n)return {map,width:mw,height:mh,best:null,ties:0,reason:'Фрагмент постоянной яркости: ZNCC не определена.'};
    let best=null,ties=0;
    for(let y=0;y<mh;y++)for(let x=0;x<mw;x++){
      const s=rect(I.sums,I.stride,x,y,w,h),q=rect(I.squares,I.stride,x,y,w,h),v=Math.max(0,q-s*s/n);
      if(v<1e-8*n)continue;
      let dot=0;for(let j=0;j<h;j++)for(let i=0;i<w;i++)dot+=(a[(y+j)*W+x+i]-s/n)*t[j*w+i];
      const score=bounded(dot/Math.sqrt(v*energy));map[y*mw+x]=score;
      if(!best||score>best.score+1e-9){best={x,y,score};ties=1;}else if(Math.abs(score-best.score)<=1e-9)ties++;
    }
    return {map,width:mw,height:mh,best,ties,reason:best?'':'Нет окон с ненулевой дисперсией.'};
  }
  function fft(re,im,inverse=false){const n=re.length;if(n<1||(n&(n-1)))throw new Error('FFT требует степень двойки');
    for(let i=1,j=0;i<n;i++){let bit=n>>1;while(j&bit){j^=bit;bit>>=1;}j^=bit;if(i<j){[re[i],re[j]]=[re[j],re[i]];[im[i],im[j]]=[im[j],im[i]];}}
    for(let size=2;size<=n;size*=2)for(let start=0;start<n;start+=size)for(let j=0;j<size/2;j++){
      const angle=(inverse?1:-1)*2*Math.PI*j/size,c=Math.cos(angle),s=Math.sin(angle),u=start+j,v=u+size/2,tr=re[v]*c-im[v]*s,ti=re[v]*s+im[v]*c;
      re[v]=re[u]-tr;im[v]=im[u]-ti;re[u]+=tr;im[u]+=ti;
    }if(inverse)for(let i=0;i<n;i++){re[i]/=n;im[i]/=n;}
  }
  function fft2(re,im,w,h,inverse=false){
    for(let y=0;y<h;y++)fft(re.subarray(y*w,(y+1)*w),im.subarray(y*w,(y+1)*w),inverse);
    const r=new Float64Array(h),v=new Float64Array(h);
    for(let x=0;x<w;x++){for(let y=0;y<h;y++){r[y]=re[y*w+x];v[y]=im[y*w+x];}fft(r,v,inverse);for(let y=0;y<h;y++){re[y*w+x]=r[y];im[y*w+x]=v[y];}}
  }
  function power2(n){let p=1;while(p<n)p*=2;return p;}
  function autocorrelation(src,minOverlap=.35){
    const w=src.width,h=src.height,a=gray(src);let mean=0;for(const v of a)mean+=v;mean/=a.length;let energy=0;
    for(let i=0;i<a.length;i++){a[i]-=mean;energy+=a[i]*a[i];}
    const mw=2*w-1,mh=2*h-1,classic=new Float64Array(mw*mh),normalized=new Float64Array(mw*mh);classic.fill(NaN);normalized.fill(NaN);
    if(energy<1e-8*w*h)return {width:mw,height:mh,classic,normalized,energy,reason:'Постоянное изображение: центрированная автокорреляция не определена.'};
    const fw=power2(mw),fh=power2(mh),re=new Float64Array(fw*fh),im=new Float64Array(re.length);
    for(let y=0;y<h;y++)for(let x=0;x<w;x++)re[y*fw+x]=a[y*w+x];
    fft2(re,im,fw,fh);for(let i=0;i<re.length;i++){re[i]=re[i]*re[i]+im[i]*im[i];im[i]=0;}fft2(re,im,fw,fh,true);
    const I=integral(a,w,h);
    for(let dy=1-h;dy<h;dy++)for(let dx=1-w;dx<w;dx++){
      const idx=(dy+h-1)*mw+dx+w-1,prod=re[((dy+fh)%fh)*fw+(dx+fw)%fw];classic[idx]=bounded(prod/energy);
      const ow=w-Math.abs(dx),oh=h-Math.abs(dy),n=ow*oh;if(n<minOverlap*w*h)continue;
      const ax=Math.max(0,-dx),ay=Math.max(0,-dy),bx=ax+dx,by=ay+dy;
      const sa=rect(I.sums,I.stride,ax,ay,ow,oh),sb=rect(I.sums,I.stride,bx,by,ow,oh),qa=rect(I.squares,I.stride,ax,ay,ow,oh),qb=rect(I.squares,I.stride,bx,by,ow,oh);
      const va=Math.max(0,qa-sa*sa/n),vb=Math.max(0,qb-sb*sb/n);
      if(va>1e-8*n&&vb>1e-8*n)normalized[idx]=bounded((prod-sa*sb/n)/Math.sqrt(va*vb));
    }
    return {width:mw,height:mh,classic,normalized,energy,fftWidth:fw,fftHeight:fh,reason:''};
  }
  function peaks(auto,w,h,{threshold=.8,minLag=4,minOverlap=.35,limit=8}={}){
    const map=auto.normalized,candidates=[];
    for(let dy=1-h;dy<h;dy++)for(let dx=1-w;dx<w;dx++){
      if(!(dy>0||(dy===0&&dx>0))||Math.hypot(dx,dy)<minLag)continue;
      const x=dx+w-1,y=dy+h-1,v=map[y*auto.width+x];if(!Number.isFinite(v)||v<threshold)continue;
      const overlap=(w-Math.abs(dx))*(h-Math.abs(dy))/(w*h);if(overlap<minOverlap)continue;
      let maximum=true;for(let j=-1;j<=1;j++)for(let i=-1;i<=1;i++){const xx=x+i,yy=y+j;if(xx>=0&&xx<auto.width&&yy>=0&&yy<auto.height&&map[yy*auto.width+xx]>v+1e-9)maximum=false;}
      if(maximum)candidates.push({dx,dy,score:v,overlap,length:Math.hypot(dx,dy)});
    }
    // Равные пики ранжируем по кратчайшему сдвигу; ±d — одна пара.
    candidates.sort((a,b)=>Math.abs(a.score-b.score)>1e-8?b.score-a.score:a.length-b.length||a.dy-b.dy||a.dx-b.dx);
    const selected=[];for(const p of candidates){if(selected.every(q=>Math.hypot(p.dx-q.dx,p.dy-q.dy)>2)){selected.push(p);if(selected.length>=limit)break;}}
    return selected;
  }
  function heat(map,w,h){const out=image(w,h);for(let i=0;i<map.length;i++){
    const v=map[i];let rgb;if(!Number.isFinite(v))rgb=[35,40,48];else if(v<0){const t=v+1;rgb=[Math.round(35+210*t),Math.round(90+155*t),235];}else{rgb=[245,Math.round(245-185*v),Math.round(235-195*v)];}
    for(let c=0;c<3;c++)out.data[4*i+c]=rgb[c];out.data[4*i+3]=255;
  }return out;}
  root.Corr={image,rng,gray,demo,crop,alter,integral,rect,match,fft,fft2,autocorrelation,peaks,heat};
})(typeof window==='undefined'?globalThis:window);
