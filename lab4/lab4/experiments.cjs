require('./correlation.js');const C=globalThis.Corr,fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib');
const dir=path.join(__dirname,'output');fs.mkdirSync(dir,{recursive:true});
function crc32(buf){let c=0xffffffff;for(const b of buf){c^=b;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0);}return(c^0xffffffff)>>>0;}
function chunk(type,data){const t=Buffer.from(type),n=Buffer.alloc(4),c=Buffer.alloc(4);n.writeUInt32BE(data.length);c.writeUInt32BE(crc32(Buffer.concat([t,data])));return Buffer.concat([n,t,data,c]);}
function png(img){const h=Buffer.alloc(13);h.writeUInt32BE(img.width);h.writeUInt32BE(img.height,4);h[8]=8;h[9]=6;const raw=Buffer.alloc((4*img.width+1)*img.height);for(let y=0;y<img.height;y++)Buffer.from(img.data.buffer,img.data.byteOffset+y*img.width*4,img.width*4).copy(raw,y*(4*img.width+1)+1);return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',h),chunk('IDAT',zlib.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]);}
function save(name,img){fs.writeFileSync(path.join(dir,name+'.png'),png(img));}
function marked(src,x,y,w,h,color=[0,255,80]){const out=C.image(src.width,src.height);out.data.set(src.data);function dot(a,b){const i=(b*src.width+a)*4;for(let c=0;c<3;c++)out.data[i+c]=color[c];}for(let i=x;i<x+w;i++){dot(i,y);dot(i,y+h-1);}for(let j=y;j<y+h;j++){dot(x,j);dot(x+w-1,j);}return out;}
const report=['# Лабораторная №4: контрольные результаты','',
'Получены запуском `node lab4/experiments.cjs` тем же вычислительным модулем, что используется браузером. Это фактические результаты алгоритмов. Время Node.js не подменяет браузерные замеры.','',
'## Поиск случайного фрагмента','',
'Исходник 192×128; фрагмент 24×20; seed=12345; полный перебор допустимых положений; карта 169×109. Координаты обозначают левый верхний угол, начало — слева сверху.','',
'| Сцена | Место вырезки | Найдено | ZNCC | Число равных максимумов |','|---|---|---|---:|---:|'];
for(const kind of ['unique','tiles','stripes','constant']){
  const src=C.demo(kind),random=C.rng(12345),x=Math.floor(random()*(src.width-24+1)),y=Math.floor(random()*(src.height-20+1)),t=C.crop(src,x,y,24,20),m=C.match(src,t);
  report.push(`| ${kind} | (${x}, ${y}) | ${m.best?`(${m.best.x}, ${m.best.y})`:'не определено'} | ${m.best?m.best.score.toFixed(9):'—'} | ${m.ties} |`);
  save(kind+'-source',m.best?marked(src,m.best.x,m.best.y,24,20):src);save(kind+'-template',t);save(kind+'-cross',C.heat(m.map,m.width,m.height));
}
report.push('','Зелёная рамка на контрольных исходниках — найденный максимум. На плитке и полосах возможны несколько равноценных мест. Постоянный фрагмент не имеет определённой ZNCC.','',
'![Уникальный фрагмент: исходник](output/unique-source.png)','','![Искомый фрагмент](output/unique-template.png)','','![Карта поиска](output/unique-cross.png)','',
'## Устойчивость к изменениям фрагмента','',
'Сцена unique; вырезка (57, 31), размер 24×20. Преобразования применяются к RGB с округлением и ограничением 0…255.','',
'| Преобразование | Найдено | ZNCC |','|---|---|---:|');
const src=C.demo(),t=C.crop(src,57,31,24,20);
for(const[name,gain,offset,noise]of [['Без изменений',1,0,0],['0,7·RGB + 20',.7,20,0],['Равномерный шум ±20',1,0,20],['Контраст 2 и ограничение диапазона',2,0,0]]){const m=C.match(src,C.alter(t,gain,offset,noise,42));report.push(`| ${name} | (${m.best.x}, ${m.best.y}) | ${m.best.score.toFixed(9)} |`);}
report.push('','## Повторяющаяся плитка','',
'Сцена 192×128, периоды по осям 24 и 16. Минимальное перекрытие 35%, порог 0,95, исключаем сдвиги длиной меньше 8.','',
'| dx | dy | ZNCC перекрытия | АКФ / энергия | Перекрытие |','|---:|---:|---:|---:|---:|');
const tiles=C.demo('tiles'),auto=C.autocorrelation(tiles,.35),peaks=C.peaks(auto,192,128,{threshold:.95,minLag:8,minOverlap:.35});
for(const p of peaks){const i=(p.dy+127)*auto.width+p.dx+191;report.push(`| ${p.dx} | ${p.dy} | ${p.score.toFixed(9)} | ${auto.classic[i].toFixed(9)} | ${(p.overlap*100).toFixed(2)}% |`);}
save('tiles-auto-normalized',C.heat(auto.normalized,auto.width,auto.height));save('tiles-auto-classic',C.heat(auto.classic,auto.width,auto.height));
report.push('',`Полная карта: ${auto.width}×${auto.height}; собственное БПФ: ${auto.fftWidth}×${auto.fftHeight}. Нулевой сдвиг находится в точке (191,127) карты.`, '',
'![Нормированная автокорреляция плитки](output/tiles-auto-normalized.png)','','![Центрированная автокорреляция плитки / энергия](output/tiles-auto-classic.png)','',
'## Полосы и неоднозначность','');
const stripes=C.demo('stripes'),sa=C.autocorrelation(stripes,.35);save('stripes-auto',C.heat(sa.normalized,sa.width,sa.height));
for(const[dx,dy]of [[24,0],[12,0],[0,8]]){const i=(dy+127)*sa.width+dx+191;report.push(`- Сдвиг (${dx},${dy}): ZNCC=${sa.normalized[i].toFixed(9)}, АКФ/энергия=${sa.classic[i].toFixed(9)}.`);}
report.push('','![Автокорреляция полос](output/stripes-auto.png)','',
'## Интерпретация','',
'1. Уникальная случайная вырезка находится в правильных координатах с коэффициентом 1.','2. Плитка имеет много идентичных фрагментов, поэтому исходная координата вырезки не является единственным возможным ответом.','3. Боковые пики плитки дают кратные сдвиги (24,0) и (0,16), а также их комбинации. При классической нормировке высота снижается с уменьшением перекрытия, при локальной ZNCC точное повторение даёт 1.','4. У вертикальных полос любой допустимый вертикальный сдвиг сохраняет структуру: карта имеет гребни. Нельзя принять произвольный вертикальный сдвиг за отдельный установленный период. Сдвиг на половину горизонтального периода меняет светлые и тёмные полосы местами и даёт −1.','5. Изменение яркости и контраста без клиппинга в идеальной арифметике не меняет ZNCC при положительном масштабе; округление, клиппинг и шум нарушают точную инвариантность.','6. Для постоянного изображения центрированная корреляция не определена: отсутствует ненулевая дисперсия.','',
'Полные формулы, объяснение параметров и порядок защиты находятся в theory.html.');
fs.writeFileSync(path.join(__dirname,'RESULTS.md'),report.join('\n'),'utf8');console.log('Saved lab4/RESULTS.md and 15 control PNG images.');
