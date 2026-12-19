const labyrinthMap = (() => {
  let tier = 'normal', date = '', mode = 'shortest', timer, version = 0;
  return async (root, lang, read, signal) => {
    const request = ++version;
    clearInterval(timer);
    const tr = (ru,en) => lang === 'ru' ? ru : en;
    const safe = s => String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
    const tiers = {normal:tr('Обычный','Normal'), cruel:tr('Жестокий','Cruel'),
      merciless:tr('Безжалостный','Merciless'), uber:tr('Вечный / Убер','Eternal / Uber')};
    const routes = {shortest:tr('Кратчайший путь к Изаро','Shortest path to Izaro'),
      shrines:tr('Тёмные святыни','Darkshrines'), keys:tr('Все ключи и Аргус','All keys and Argus')};
    const icons = {
      start:['▶','#88d9ff','Вход','Entrance'], boss:['☠','#ff8984','Изаро','Izaro'],
      Hidden:['♜','#66dc9f','Тёмная святыня','Darkshrine'], Argus:['♞','#ff8984','Аргус','Argus'],
      GoldKey:['⚿','#ffbe54','Золотой ключ','Golden key'], GoldDoor:['▥','#ffbe54','Золотая дверь','Golden door'],
      SilverKey:['⚿','#d2daea','Серебряный ключ','Silver key'], SilverDoorReward:['▣','#d2daea','Серебряная дверь и тайник','Silver door and cache'],
      SecretPassage:['⇄','#59d4dc','Тайный проход','Secret passage'], Trinket:['♢','#ffbe54','Забытый реликварий','Forgotten reliquary'],
      Gauntlet:['♨','#b4a5ff','Коридор ловушек','Gauntlet'], Puzzle:['✦','#b4a5ff','Головоломка','Puzzle'],
      Payload:['◈','#b4a5ff','Сопровождение','Escort']
    };
    const mechanics = {ChronoStatues:['Статуи времени','Chrono statues'],ToggleStatues:['Переключаемые статуи','Toggle statues'],
      Portals:['Порталы защитников','Portals'],Gargoyles:['Горгульи','Gargoyles'],Lieutenants:['Лейтенанты','Lieutenants'],
      PowerSymbols:['Символы силы','Power symbols'],PowerPylons:['Пилоны силы','Power pylons'],Elemental:['Стихии','Elementals'],
      ChargeDisruptors:['Прерыватели зарядов','Charge disruptors'],Pedestals:['Пьедесталы','Pedestals'],BossFriend:['Союзник Изаро','Izaro’s ally']};
    const key = id => id === 'GoldDoorModal' ? 'GoldDoor' : id;
    const label = id => icons[key(id)] ? tr(...icons[key(id)].slice(2)) :
      tr(...(mechanics[id.replace(/(Normal|Cruel|Merciless|Endgame)?\d+$/,'')] || [safe(id),safe(id)]));
    const marks = r => [...(!r.index ? ['start'] : []), ...(r.izaro ? ['boss'] : []),
      ...r.secrets.map(s=>key(s.id)).filter(k=>icons[k])];
    const summary = r => r.secrets.map(s=>label(s.id)).join(' · ');
    const reload = () => labyrinthMap(root,lang,read,signal);
    root.innerHTML = `<div class="lm">
      <div class="lm-bar">${Object.entries(tiers).map(([k,v])=>`<button class="btn" data-tier="${k}" aria-pressed="${tier===k}">${v}</button>`).join('')}
      <input type="date" min="1970-01-01" aria-label="UTC" value="${date}"><button class="btn" data-today>${tr('Сегодня','Today')}</button>
      <select aria-label="${tr('Маршрут','Route')}">${Object.entries(routes).map(([k,v])=>`<option value="${k}">${v}</option>`).join('')}</select></div>
      <div class="lm-body"><div class="lm-chart">${tr('Загрузка…','Loading…')}</div><aside></aside></div>
      <div class="lm-legend"><span>━ ${tr('Маршрут','Route')}</span>${Object.entries(icons).map(([k,[symbol]])=>
        `<span><b class="lm-sym" data-kind="${k}">${symbol}</b> ${label(k)}</span>`).join('')}</div></div>`;
    const box = root.firstElementChild, find = s => box.querySelector(s);
    box.querySelectorAll('[data-tier]').forEach(b=>b.onclick=()=>{tier=b.dataset.tier;reload();});
    find('[data-today]').onclick=()=>{date='';reload();};
    find('input').onchange=e=>{date=e.target.value;reload();};
    find('select').value=mode;
    find('select').onchange=e=>{mode=e.target.value;reload();};
    try {
      const res = await read('/api/labyrinth?difficulty='+tier+(date?'&date='+date:''));
      if (!res.ok) throw Error();
      const info = res.data;
      if (signal.aborted || !box.isConnected || version!==request) return;
      find('input').value=info.date;
      const {rooms,edges}=info.graph, path=info.graph[mode];
      const xy = r => [39+90*(r.slot*4+r.x),72+r.y*122];
      const line = e => {
        const [x,y]=xy(rooms[e.from]), [u,v]=xy(rooms[e.to]);
        const active = path.some((n,i)=> (n===e.from && path[i+1]===e.to)||(n===e.to && path[i+1]===e.from));
        const color = e.kind==='gold'?'#ffbe54':e.kind==='secret'?'#59d4dc':active?'#94a8ff':'#434d64';
        return `<path class="${active?'lm-route':''}" stroke="${color}" stroke-width="${active?5:2.5}" fill="none"
          d="M ${x} ${y} ${e.kind==='secret'?`Q ${(x+u)/2} ${(y+v)/2-45}`:'L'} ${u} ${v}" ${e.kind==='secret'?'stroke-dasharray="7 6"':''}/>`;
      };
      find('.lm-chart').innerHTML=`<svg viewBox="0 0 1070 380" role="group" aria-label="${tiers[tier]}">
        <path stroke="#354055" stroke-dasharray="4 7" d="M354 18V362M714 18V362"/>
        ${edges.map(line).join('')}${rooms.map(r=>{
          const list=marks(r), color=r.izaro?'#ff8984':path.includes(r.index)?'#a4b6ff':'#8490a7';
          return `<g transform="translate(${xy(r)})" tabindex="0" role="button" data-room="${r.index}">
            <title>${r.index+1} · ${safe(r.name)} · ${summary(r)}</title>
            <circle r="20" stroke="${color}" stroke-width="2.5" fill="${path.includes(r.index)?'#283359':'#151923'}"/>
            <text y="6" fill="white">${r.index+1}</text>${list.map((k,i)=>`<text x="${(i-(list.length-1)/2)*23}" y="-27" fill="${icons[k][1]}" font-size="23">${icons[k][0]}</text>`).join('')}</g>`;
        }).join('')}</svg><div>${path.length?path.map(i=>i+1).join(' → '):tr('Путь недоступен','Route unavailable')}</div>`;
      find('aside').innerHTML=`<small>${tr('Сид','Seed')} ${info.seed} · ${tr('Сброс через','Reset in')} <time></time> UTC</small>
        <div class="lm-detail"></div><h3>${label('boss')}</h3>
        ${rooms.filter(r=>r.izaro).map(r=>`<p>${r.izaro} (#${r.index+1}) · ${summary(r)}</p>`).join('')}
        <small>${tr('Финал даёт 1 ключ от сокровищницы плюс бонусы святынь.','Final reward is 1 Treasure Key plus shrine bonuses.')}</small>`;
      function select(i) {
        const r=rooms[i];
        box.querySelectorAll('[data-room]').forEach(n=>n.classList.toggle('selected',+n.dataset.room===i));
        find('.lm-detail').innerHTML=`<h3>${i+1} · ${safe(r.name)}</h3><small>${path.includes(i)?tr('На маршруте','On route'):tr('Вне маршрута','Off route')}</small>
          <p>${summary(r)||tr('Без особых событий','No special events')}</p>
          ${r.secrets.some(s=>['Gauntlet','Puzzle','Payload'].includes(s.id))?`<p>${tr('Возможная награда — Любопытный ларец','Possible reward — Curious Lockbox')}</p>`:''}
          ${tr('Выходы','Exits')} ${[...new Set(r.links)].map(j=>`<button class="btn sm" data-exit="${j}">${j+1}</button>`).join(' ')}`;
        box.querySelectorAll('[data-exit]').forEach(n=>n.onclick=()=>select(+n.dataset.exit));
      }
      box.querySelectorAll('[data-room]').forEach(n=>{
        n.onclick=()=>select(+n.dataset.room);
        n.onkeydown=e=>{if(['Enter',' '].includes(e.key)){e.preventDefault();n.onclick();}};
      });
      select(0);
      function tick() {
        if (!box.isConnected) return clearInterval(timer);
        const ms=Date.parse(info.reset)-Date.now();
        if (ms<=0) return read.refresh();
        find('time').textContent=new Date(ms).toISOString().slice(11,19);
      }
      timer=setInterval(tick,1000);
      signal.onabort = () => clearInterval(timer);
      tick();
    } catch {
      if (signal.aborted || !box.isConnected || version!==request) return;
      find('.lm-chart').textContent=tr('Не удалось загрузить карту. Проверьте дату.','Map unavailable. Check the date.');
    }
  };
})();
