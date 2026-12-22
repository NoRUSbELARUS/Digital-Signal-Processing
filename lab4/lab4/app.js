'use strict';
const $=id=>document.getElementById(id),C=window.Corr;
let sourceUpload=null,templateUpload=null,result=null,selected=0;
function paint(id,img){const canvas=$(id);canvas.width=img.width;canvas.height=img.height;canvas.getContext('2d').putImageData(new ImageData(new Uint8ClampedArray(img.data),img.width,img.height),0,0);}
function frame(canvas,x,y,w,h,color,dashed=false){const c=canvas.getContext('2d');c.strokeStyle=color;c.lineWidth=1;c.setLineDash(dashed?[3,2]:[]);c.strokeRect(x+.5,y+.5,Math.max(0,w-1),Math.max(0,h-1));c.setLineDash([]);}
function dot(canvas,x,y,color){const c=canvas.getContext('2d');c.strokeStyle=color;c.lineWidth=1;c.beginPath();c.arc(x+.5,y+.5,3,0,2*Math.PI);c.stroke();}
function chart(id,series,xmin,xmax,xLabel){
  const canvas=$(id),bounds=canvas.getBoundingClientRect(),dpr=devicePixelRatio||1;canvas.width=Math.round(bounds.width*dpr);canvas.height=Math.round(bounds.height*dpr);const c=canvas.getContext('2d');c.scale(dpr,dpr);
  const w=bounds.width,h=bounds.height,L=48,R=20,T=20,B=44,X=x=>L+(x-xmin)/(xmax-xmin||1)*(w-L-R),Y=y=>T+(1-y)/2*(h-T-B);c.font='11px Segoe UI';
  for(let i=0;i<=4;i++){const v=-1+i*.5,y=Y(v),x=xmin+(xmax-xmin)*i/4;c.strokeStyle='#e4eaf2';c.beginPath();c.moveTo(L,y);c.lineTo(w-R,y);c.stroke();c.fillStyle='#53687c';c.textAlign='right';c.fillText(v.toFixed(1),L-8,y+4);c.textAlign='center';c.fillText(x.toFixed(0),X(x),h-B+18);}
  c.save();c.beginPath();c.rect(L,T,w-L-R,h-T-B);c.clip();
  for(const s of series){c.strokeStyle=s.color;c.lineWidth=1.5;c.beginPath();let active=false;for(let i=0;i<s.values.length;i++){const v=s.values[i];if(!Number.isFinite(v)){active=false;continue;}const x=X(s.start+i),y=Y(v);if(active)c.lineTo(x,y);else c.moveTo(x,y);active=true;}c.stroke();}
  c.restore();c.fillStyle='#20364a';c.textAlign='left';c.fillText('Корреляция',5,12);c.textAlign='right';c.fillText(xLabel,w-R,h-4);
}
function render(){
  if(!result)return;const r=result,{src,template,cross,auto,peaks}=r,w=src.width,h=src.height;
  paint('source',src);if(cross.best)frame($('source'),cross.best.x,cross.best.y,template.width,template.height,'#00ff77');
  if(r.origin)frame($('source'),r.origin.x,r.origin.y,template.width,template.height,'#ffffff',true);
  paint('template',template);paint('crossMap',C.heat(cross.map,cross.width,cross.height));if(cross.best)dot($('crossMap'),cross.best.x,cross.best.y,'#000');
  const row=cross.best?cross.best.y:Math.floor(cross.height/2);
  chart('crossProfile',[{values:cross.map.subarray(row*cross.width,(row+1)*cross.width),start:0,color:'#355baf'}],0,cross.width-1,'x, пиксель');
  const mode=$('autoMode').value,map=mode==='classic'?auto.classic:auto.normalized;
  paint('autoMap',C.heat(map,auto.width,auto.height));dot($('autoMap'),w-1,h-1,'#111');
  $('autoInfo').textContent=`Карта ${auto.width}×${auto.height}. dx: ${1-w}…${w-1}, dy: ${1-h}…${h-1}. Нулевой сдвиг — (${w-1}, ${h-1}) на карте. ${mode==='classic'?'R(0,0)=1; высота боковых пиков зависит и от площади перекрытия.':`ZNCC вычислена только при перекрытии не менее ${r.p.overlap}%.`}`;
  paint('repeats',src);
  if(peaks.length){selected=Math.min(selected,peaks.length-1);const p=peaks[selected],x=Math.max(0,-p.dx),y=Math.max(0,-p.dy),bw=Math.min(24,w-Math.abs(p.dx)),bh=Math.min(16,h-Math.abs(p.dy));
    frame($('repeats'),x,y,bw,bh,'#00ff77');frame($('repeats'),x+p.dx,y+p.dy,bw,bh,'#ffcf40');
    dot($('autoMap'),p.dx+w-1,p.dy+h-1,'#000');dot($('autoMap'),-p.dx+w-1,-p.dy+h-1,'#000');
    const local=C.match(C.crop(src,x,y,bw,bh),C.crop(src,x+p.dx,y+p.dy,bw,bh));
    $('repeatInfo').textContent=`Сдвиг (${p.dx}, ${p.dy}) пикс.; ZNCC перекрытия ${p.score.toFixed(6)}. Зелёный и жёлтый прямоугольники — пример двух областей при этом сдвиге; их локальная ZNCC: ${local.best?local.best.score.toFixed(6):'не определена'}. Глобальный пик сам по себе не доказывает совпадение каждого фрагмента.`;
  }else $('repeatInfo').textContent=auto.reason||'При выбранном пороге и ограничениях кандидаты повторения не найдены. Это не доказывает отсутствие любых локальных повторов.';
  const horizontal=map.subarray((h-1)*auto.width,h*auto.width),vertical=Float64Array.from({length:auto.height},(_,i)=>map[i*auto.width+w-1]);
  chart('autoProfile',[{values:horizontal,start:1-w,color:'#355baf'},{values:vertical,start:1-h,color:'#d97c26'}],Math.min(1-w,1-h),Math.max(w-1,h-1),'Сдвиг, пиксели');
  $('peaks').replaceChildren(...peaks.map((p,i)=>{const tr=document.createElement('tr');if(i===selected)tr.className='selected';const td=document.createElement('td'),button=document.createElement('button');button.textContent=i===selected?'Выбран':'Показать';button.addEventListener('click',()=>{selected=i;render();});td.append(button);tr.append(td);for(const v of[p.dx,p.dy,p.score.toFixed(6),(p.overlap*100).toFixed(1)+'%']){const cell=document.createElement('td');cell.textContent=v;tr.append(cell);}return tr;}));
}
function parameters(){const p={scene:$('scene').value,templateMode:$('templateMode').value};for(const id of ['tw','th','seed','gain','offset','noise','overlap','threshold','minLag'])p[id]=Number($(id).value);return p;}
function calculate(){if(!$('controls').reportValidity())return;const p=parameters();let src,template,origin=null;
  try{src=p.scene==='upload'?sourceUpload:C.demo(p.scene);if(!src)throw new Error('Загрузите исходник.');
    if(p.templateMode==='upload'){template=templateUpload;if(!template)throw new Error('Загрузите фрагмент.');}
    else{if(p.tw>src.width||p.th>src.height)throw new Error('Уменьшите размер вырезки: она должна помещаться в исходнике.');const random=C.rng(p.seed);origin={x:Math.floor(random()*(src.width-p.tw+1)),y:Math.floor(random()*(src.height-p.th+1))};template=C.crop(src,origin.x,origin.y,p.tw,p.th);}
    if(template.width>src.width||template.height>src.height)throw new Error('Фрагмент должен помещаться в исходном изображении.');template=C.alter(template,p.gain,p.offset,p.noise,p.seed+1);
  }catch(e){$('status').textContent=e.message;return;}
  $('run').disabled=true;$('status').textContent='Вычисляю взаимную корреляцию и автокорреляцию…';
  setTimeout(()=>{try{
    let start=performance.now();const cross=C.match(src,template),crossTime=performance.now()-start;start=performance.now();const auto=C.autocorrelation(src,p.overlap/100),autoTime=performance.now()-start,peaks=C.peaks(auto,src.width,src.height,{threshold:p.threshold,minLag:p.minLag,minOverlap:p.overlap/100});
    result={p,src,template,origin,cross,auto,peaks,crossTime,autoTime};selected=0;render();
    $('templateInfo').textContent=`${template.width}×${template.height} пикс. ${origin?`Вырезка: x=${origin.x}, y=${origin.y}; seed=${p.seed}.`:'Отдельный загруженный файл.'} Контраст ${p.gain}; яркость ${p.offset}; шум ±${p.noise}.`;
    let text=cross.best?`Максимум: x=${cross.best.x}, y=${cross.best.y}; ZNCC=${cross.best.score.toFixed(8)}. Число равных максимумов (допуск 10⁻⁹): ${cross.ties}. `:cross.reason;
    if(cross.best&&origin){const distance=Math.hypot(cross.best.x-origin.x,cross.best.y-origin.y);text+=`Расстояние до места вырезки: ${distance.toFixed(2)} пикс. `;}
    if(cross.ties>1)text+='Поиск неоднозначен: показан первый максимум в порядке обхода строк. ';
    if(cross.best&&cross.best.score<.8)text+='Сходство невысокое: это лучший кандидат, а не подтверждённое совпадение. ';
    $('matchInfo').textContent=text;
    $('peakNote').textContent=peaks.length?`Показано ${peaks.length} кандидатов. Высокая корреляция может означать периодический узор, протяжённую гладкую структуру или неоднозначность; оцените карту и сечения.`:auto.reason||'Нет боковых локальных максимумов выше порога при заданных ограничениях.';
    $('timing').textContent=`Взаимная корреляция: ${crossTime.toFixed(2)} мс; автокорреляция: ${autoTime.toFixed(2)} мс. ${auto.fftWidth?`Размер собственного 2D БПФ: ${auto.fftWidth}×${auto.fftHeight}.`:''} Одиночные замеры без рисования Canvas.`;
    $('status').textContent=`Готово. Исходник ${src.width}×${src.height}, карта поиска ${cross.width}×${cross.height}.`;$('export').disabled=false;
  }catch(e){$('status').textContent='Ошибка: '+e.message;}finally{$('run').disabled=false;}},30);
}
$('controls').addEventListener('submit',e=>{e.preventDefault();calculate();});
$('random').addEventListener('click',()=>{$('seed').value=(Number($('seed').value)+1)>>>0;$('templateMode').value='crop';calculate();});
document.querySelectorAll('[data-demo]').forEach(button=>button.addEventListener('click',()=>{const p={scene:button.dataset.demo,templateMode:'crop',tw:24,th:20,seed:12345,gain:1,offset:0,noise:0,overlap:35,threshold:.95,minLag:8};for(const[key,value]of Object.entries(p))$(key).value=value;calculate();}));
const versions={source:0,template:0};
function loadFile(file,kind){const version=++versions[kind],url=URL.createObjectURL(file),img=new Image();$('status').textContent='Читаю изображение…';img.onload=()=>{try{
  if(version!==versions[kind])return;const W=img.naturalWidth,H=img.naturalHeight;if(W*H>20000000)throw new Error('Исходник больше 20 млн пикселей; загрузите уменьшенную копию.');
  if(kind==='template'&&(W>64||H>64))throw new Error('Отдельный фрагмент должен быть не больше 64×64. Масштаб автоматически не изменяется.');
  const canvas=document.createElement('canvas');canvas.width=W;canvas.height=H;const c=canvas.getContext('2d');c.drawImage(img,0,0);const raw=c.getImageData(0,0,W,H),scale=kind==='source'?Math.min(1,192/Math.max(W,H)):1,w=Math.max(1,Math.round(W*scale)),h=Math.max(1,Math.round(H*scale)),out=C.image(w,h);
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){const xx=Math.min(W-1,Math.floor((x+.5)*W/w)),yy=Math.min(H-1,Math.floor((y+.5)*H/h)),i=(yy*W+xx)*4,j=(y*w+x)*4,a=raw.data[i+3]/255;for(let ch=0;ch<3;ch++)out.data[j+ch]=Math.round(a*raw.data[i+ch]+(1-a)*255);out.data[j+3]=255;}
  if(kind==='source'){sourceUpload=out;$('scene').querySelector('[value="upload"]').disabled=false;$('scene').value='upload';$('tw').value=Math.min(Number($('tw').value),w);$('th').value=Math.min(Number($('th').value),h);}else{templateUpload=out;$('templateMode').querySelector('[value="upload"]').disabled=false;$('templateMode').value='upload';}calculate();
  }catch(e){$('status').textContent=e.message;}finally{URL.revokeObjectURL(url);}};img.onerror=()=>{URL.revokeObjectURL(url);$('status').textContent='Не удалось прочитать изображение.';};img.src=url;
}
$('sourceFile').addEventListener('change',()=>{if($('sourceFile').files[0])loadFile($('sourceFile').files[0],'source');});$('templateFile').addEventListener('change',()=>{if($('templateFile').files[0])loadFile($('templateFile').files[0],'template');});
$('autoMode').addEventListener('change',render);window.addEventListener('resize',render);
function download(blob,name){const url=URL.createObjectURL(blob),a=document.createElement('a');a.href=url;a.download=name;a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);}
document.querySelectorAll('[data-save]').forEach(button=>button.addEventListener('click',()=>{if(result)$(button.dataset.save).toBlob(blob=>{if(blob)download(blob,'lab4-'+button.dataset.save+'.png');},'image/png');}));
$('export').addEventListener('click',()=>{if(!result)return;const r=result,payload={parameters:r.p,source:{width:r.src.width,height:r.src.height},template:{width:r.template.width,height:r.template.height},origin:r.origin,cross:{width:r.cross.width,height:r.cross.height,best:r.cross.best,ties:r.cross.ties,map:Array.from(r.cross.map)},auto:{width:r.auto.width,height:r.auto.height,zero:{x:r.src.width-1,y:r.src.height-1},classic:Array.from(r.auto.classic),normalized:Array.from(r.auto.normalized)},peaks:r.peaks,timingMs:{cross:r.crossTime,auto:r.autoTime}};download(new Blob([JSON.stringify(payload)],{type:'application/json'}),'lab4-results.json');});
calculate();
