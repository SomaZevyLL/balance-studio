const BUILDER_CLASS_ART = {
  'Amulets': 'Art/2DItems/Amulets/Amulet7',
  'Rings': 'Art/2DItems/Rings/Ring1',
  'Belts': 'Art/2DItems/Belts/Belt1',
  'Body Armours': 'Art/2DItems/Armours/BodyArmours/BodyStr2B',
  'Boots': 'Art/2DItems/Armours/Boots/BootsStr1',
  'Gloves': 'Art/2DItems/Armours/Gloves/GlovesStr1',
  'Helmets': 'Art/2DItems/Armours/Helmets/HelmetStr11',
  'Shields': 'Art/2DItems/Armours/Shields/ShieldStrInt4',
  'Quivers': 'Art/2DItems/Quivers/TriggerQuiverBase',
  'Bows': 'Art/2DItems/Weapons/TwoHandWeapons/Bows/Bow2',
  'Claws': 'Art/2DItems/Weapons/OneHandWeapons/Claws/Claw7',
  'Daggers': 'Art/2DItems/Weapons/OneHandWeapons/Daggers/BinosKitchenKnife',
  'Rune Daggers': 'Art/2DItems/Weapons/OneHandWeapons/Daggers/BinosKitchenKnife',
  'One Hand Axes': 'Art/2DItems/Weapons/OneHandWeapons/OneHandAxes/Alexaxe',
  'One Hand Maces': 'Art/2DItems/Weapons/OneHandWeapons/OneHandMaces/AmericsMaul',
  'One Hand Swords': 'Art/2DItems/Weapons/OneHandWeapons/OneHandSwords/AhnsMight',
  'Thrusting One Hand Swords': 'Art/2DItems/Weapons/OneHandWeapons/Rapiers/Aurumvorax',
  'Sceptres': 'Art/2DItems/Weapons/OneHandWeapons/Scepters/scepter6',
  'Wands': 'Art/2DItems/Weapons/OneHandWeapons/Wands/Wand1',
  'Staves': 'Art/2DItems/Weapons/TwoHandWeapons/Staves/BatteryofYixavim',
  'Warstaves': 'Art/2DItems/Weapons/TwoHandWeapons/Staves/BatteryofYixavim',
  'Fishing Rods': 'Art/2DItems/Weapons/TwoHandWeapons/Staves/BatteryofYixavim',
  'Two Hand Axes': 'Art/2DItems/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe1',
  'Two Hand Maces': 'Art/2DItems/Weapons/TwoHandWeapons/TwoHandMaces/BrainScrambler',
  'Two Hand Swords': 'Art/2DItems/Weapons/TwoHandWeapons/TwoHandSwords/CosmicForge',
  'Jewels': 'Art/2DItems/Jewels/basicstr',
  'Abyss Jewels': 'Art/2DItems/Jewels/SearchingEye',
  'Life Flasks': 'Art/2DItems/Flasks/lifeflask1',
  'Hybrid Flasks': 'Art/2DItems/Flasks/lifeflask1',
  'Mana Flasks': 'Art/2DItems/Flasks/manaflask1',
  'Utility Flasks': 'Art/2DItems/Flasks/diamond',
  'Tinctures': 'Art/2DItems/Flasks/diamond',
  'Maps': 'Art/2DItems/Maps/HarbingerWhite',
  'Idols': 'Art/2DItems/Relics/AtlasRelic1x1',
  'Relics': 'Art/2DItems/Relics/RelicBase1x2',
  'Charms': 'Art/2DItems/Jewels/AfflictionJewel'
};

const itemBuilder = (() => {
  let item, current, label = '', revision = 0, previewTimer;
  let cached, mounted;
  const plural = cls => ({Staff:'Staves', Warstaff:'Warstaves'})[cls] ||
    (BUILDER_CLASS_ART[cls] ? cls : cls + 's');
  const isMap = cls => plural(cls) === 'Maps';

  return async (root, language, signal) => {
    if (mounted?.language === language && mounted.resume(signal)) return;
    mounted = null;
    const tr = (ru,en) => language === 'ru' ? ru : en;
    const loading = tr('Загрузка…','Loading…');
    const error = tr('Не удалось выполнить запрос. Проверьте предмет и подключение.','Request failed. Check the item and connection.');
    const rarities = {normal:tr('Обычный','Normal'), magic:tr('Волшебный','Magic'), rare:tr('Редкий','Rare'), unique:tr('Уникальный','Unique')};
    const kinds = {prefix:tr('Префиксы','Prefixes'), suffix:tr('Суффиксы','Suffixes'), implicit:tr('Собственные','Implicits'),
      crafted:tr('Крафт','Crafted'), enchant:tr('Чары','Enchants'), corruption:tr('Осквернения','Corruptions'), unique:rarities.unique};
    const flags = {corrupted:tr('Осквернён','Corrupted'),split:tr('Расколот','Split'),synthesised:tr('Синтезирован','Synthesised'),mirrored:tr('Отражён','Mirrored')};
    const influences = {shaper:tr('Создатель','Shaper'),elder:tr('Древний','Elder'),crusader:tr('Крестоносец','Crusader'),
      redeemer:tr('Избавительница','Redeemer'),hunter:tr('Охотник','Hunter'),warlord:tr('Вождь','Warlord')};
    const states = {...flags,...influences};
    const opt = (value,text) => `<option value="${esc(value)}">${esc(text)}</option>`;
    const choices = obj => Object.entries(obj).map(([k,v])=>opt(k,v)).join('');
    const level = tr('Уровень предмета','Item level'), quality = tr('Качество','Quality');
    const importTitle = tr('Импорт из PoB / игры','Import from PoB / game');
    const id = ++revision;
    root.textContent = loading;
    const stopSkel = typeof bsDelayedSkeleton === 'function' ? bsDelayedSkeleton(root, 'builder') : () => {};
    const result = cached || await apiRequest('/api/builder/catalog', {signal});
    stopSkel();
    if (signal.aborted || id!==revision) return;
    if (!result.ok) { root.textContent=error; return; }
    cached = result;
    const {catalog,targets} = cached.data;
    const targetOptions = () => opt('',tr('Выберите персонажа','Select character')) +
      targets.map((p,i)=>opt(i,p.name+' · '+(p.online?tr('в игре','online'):tr('офлайн','offline')))).join('');
    let uniqueSource, uniqueArt;
    function syncArt() {
      if (typeof allUniques !== 'undefined' && uniqueSource !== allUniques) {
        uniqueSource = allUniques;
        uniqueArt = new Map(allUniques.map(u => [u.key, u.iconArt]));
      }
    }
    syncArt();
    const bases = new Map(catalog.bases.map(b=>[b.id,b]));
    const classes = [...new Set(catalog.bases.map(b=>b.class))].sort();
    const formatClassLabel = c => {
      const key = String(c || '').replace(/\s+/g, '');
      const ruMap = {
        AbyssJewel: 'Самоцвет Бездны (Abyss Jewel)',
        AbyssJewels: 'Самоцвет Бездны (Abyss Jewel)',
        Amulet: 'Амулет', Amulets: 'Амулет',
        Belt: 'Пояс', Belts: 'Пояс',
        BodyArmour: 'Нательный доспех', BodyArmours: 'Нательный доспех',
        Boots: 'Сапоги', Bow: 'Лук', Bows: 'Лук',
        Claw: 'Коготь', Claws: 'Коготь',
        Dagger: 'Кинжал', Daggers: 'Кинжал',
        RuneDagger: 'Рунический кинжал', RuneDaggers: 'Рунический кинжал',
        DeepwaterChart: 'Морская карта (Deepwater)',
        FishingRod: 'Удочка', FishingRods: 'Удочка',
        Gloves: 'Перчатки', Helmet: 'Шлем', Helmets: 'Шлем',
        HybridFlask: 'Гибридный флакон', HybridFlasks: 'Гибридный флакон',
        Jewel: 'Самоцвет', Jewels: 'Самоцвет',
        LifeFlask: 'Флакон жизни', LifeFlasks: 'Флакон жизни',
        ManaFlask: 'Флакон маны', ManaFlasks: 'Флакон маны',
        Map: 'Карта', Maps: 'Карта',
        OneHandAxe: 'Одноручный топор', OneHandAxes: 'Одноручный топор',
        OneHandMace: 'Одноручная булава', OneHandMaces: 'Одноручная булава',
        OneHandSword: 'Одноручный меч', OneHandSwords: 'Одноручный меч',
        Quiver: 'Колчан', Quivers: 'Колчан',
        Ring: 'Кольцо', Rings: 'Кольцо',
        Sceptre: 'Скипетр', Sceptres: 'Скипетр',
        Shield: 'Щит', Shields: 'Щит',
        Staff: 'Посох', Staves: 'Посох',
        ThrustingOneHandSword: 'Шпага', ThrustingOneHandSwords: 'Шпага',
        Tincture: 'Настойка (Tincture)', Tinctures: 'Настойка (Tincture)',
        TwoHandAxe: 'Двуручный топор', TwoHandAxes: 'Двуручный топор',
        TwoHandMace: 'Двуручная булава', TwoHandMaces: 'Двуручная булава',
        TwoHandSword: 'Двуручный меч', TwoHandSwords: 'Двуручный меч',
        UtilityFlask: 'Особый флакон', UtilityFlasks: 'Особый флакон',
        Wand: 'Жезл', Wands: 'Жезл',
        Warstaff: 'Боевой посох', Warstaves: 'Боевой посох',
      };
      if (language === 'ru' && ruMap[key]) return ruMap[key];
      return String(c || '').replace(/([a-z0-9])([A-Z])/g, '$1 $2').replace(/_/g, ' ').trim();
    };
    const groupsByKey = new Map();
    for (const b of catalog.bases) {
      const gk = `${b.class}|${b.name}`;
      if (!groupsByKey.has(gk)) groupsByKey.set(gk, []);
      groupsByKey.get(gk).push(b);
    }
    for (const arr of groupsByKey.values()) {
      arr.sort((a, b) => Number(b.id.includes('MapWorlds')) - Number(a.id.includes('MapWorlds')) || b.dropLevel - a.dropLevel);
    }
    const mapTier = b => isMap(b.class) && b.dropLevel >= 68 ? b.dropLevel - 67 : 0;
    const baseArt = (b, uniqueKey = '') => {
      return (uniqueKey && uniqueArt?.get(uniqueKey)) || BUILDER_CLASS_ART[plural(b?.class)] || '';
    };
    const iconHtml = (b, uniqueKey, size, isUnique, extraCls = '') => {
      const art = baseArt(b, uniqueKey);
      const kind = isUnique ? 'unique' : 'item';
      const cls = `ib-ico-frame ib-ico-${size}${isUnique ? ' is-unique' : ''}${extraCls ? ' ' + extraCls : ''}`;
      if (!art) return `<span class="${cls}" aria-hidden="true"><span class="bs-ico-fallback">${BS_ICO_SVG[kind] || BS_ICO_SVG.item}</span></span>`;
      return `<span class="${cls}" aria-hidden="true"><img width="${size}" height="${size}" data-kind="${kind}" loading="lazy" decoding="async" alt="" src="/api/portal/icon?art=${encodeURIComponent(art)}&v=3" onerror="bsIconFail(this)"></span>`;
    };
    let options = new Map(), busy = false, pending = false, previewVersion = 0, mapTierRange = 'all';
    const find = selector => root.querySelector(selector);
    const all = selector => root.querySelectorAll(selector);
    const post = (op,payload,valid) => apiRequest('/api/builder/'+op,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(payload)},valid);
    root.innerHTML = `<div class="ib">
      <div class="card ib-source">
        <h3>${tr('База предмета','Item base')}</h3>
        <select data-class>${opt('',tr('Все категории','All categories'))}${classes.map(c=>opt(c,formatClassLabel(c))).join('')}</select>
        <div class="ib-tier-bar hidden" data-tier-bar>
          <button type="button" class="pill active" data-tier="all">${tr('Все тиры','All tiers')}</button>
          <button type="button" class="pill" data-tier="1-5">T1–T5</button>
          <button type="button" class="pill" data-tier="6-10">T6–T10</button>
          <button type="button" class="pill" data-tier="11-16">T11–T16</button>
        </div>
        <input class="input" type="search" data-search placeholder="${tr('Поиск базы или уника','Search bases or uniques')}">
        <div class="ib-bases"></div>
      </div>
      <div class="card ib-edit"></div>
      <div class="card ib-side">
        <div class="ib-row"><h3>${tr('Предпросмотр','Preview')}</h3><button class="btn sm" data-import>${importTitle}</button></div>
        <div class="ib-tip"></div>
        <input type="text" maxlength="120" data-label placeholder="${tr('Название шаблона','Template name')}">
        <div class="ib-row"><button class="btn" data-save>${tr('Сохранить в библиотеку','Save to library')}</button>
          <button class="btn" data-copy>${tr('Копия','Duplicate')}</button></div>
        <div class="ib-delivery">
          <h3>${tr('Получатель','Recipient')}</h3>
          <select data-target aria-label="${tr('Персонаж','Character')}">${targetOptions()}</select>
          <button class="btn sm" data-reload>${tr('Обновить персонажей и библиотеку','Refresh characters and library')}</button>
          <button class="btn primary" data-give>${tr('Выдать персонажу','Give to character')}</button>
        </div>
        <output role="status"></output>
        <h3>${tr('Библиотека','Library')}</h3><div class="ib-library"></div>
      </div>
      <dialog><h3>${importTitle}</h3><textarea rows="14" maxlength="32000" placeholder="Ctrl+V"></textarea>
        <div class="ib-row"><button class="btn primary" data-parse>${tr('Импортировать','Import')}</button>
        <button class="btn" data-cancel>${tr('Отмена','Cancel')}</button></div></dialog>
    </div>`;
    const status = s => find('output').textContent=s;
    function tierMatch(b) {
      if (mapTierRange === 'all' || !isMap(b.class)) return true;
      const t = mapTier(b);
      if (mapTierRange === '1-5') return t >= 1 && t <= 5;
      if (mapTierRange === '6-10') return t >= 6 && t <= 10;
      return t >= 11 && t <= 16;
    }
    const list = find('.ib-bases');
    const batchSize = 80;
    let rows = [], cursor = 0, searchTimer, lastQuery;
    const selected = r => r.key ? r.base === item?.base && item.unique === r.key :
      !item?.unique && r.variants.some(v => v.id === item?.base);
    function updateSelection() {
      list.querySelector('[aria-pressed="true"]')?.setAttribute('aria-pressed', 'false');
      const index = rows.findIndex(selected);
      if (index >= 0) list.children[index]?.setAttribute('aria-pressed', 'true');
    }
    function listBases() {
      clearTimeout(searchTimer);
      lastQuery = find('[data-search]').value;
      const q=find('[data-search]').value.trim().toLowerCase(), cls=find('[data-class]').value;
      const tierBar = find('[data-tier-bar]');
      if (tierBar) tierBar.classList.toggle('hidden', !isMap(cls));
      rows = [];
      for (const allVariants of groupsByKey.values()) {
        const b = allVariants[0];
        if ((cls && b.class !== cls) || !b.name.toLowerCase().includes(q)) continue;
        const variants = isMap(cls) && mapTierRange !== 'all' ? allVariants.filter(tierMatch) : allVariants;
        if (variants.length) rows.push({ base: variants[0].id, name: b.name, variants });
      }
      if (q) for (const u of catalog.uniques) {
        const b = bases.get(u.base);
        if (b && (!cls || (b.class === cls && tierMatch(b))) && u.name.toLowerCase().includes(q)) rows.push(u);
      }
      cursor = 0;
      list.textContent = rows.length ? '' : tr('Нет совпадений','No matches');
      list.scrollTop = 0;
      appendBases();
    }
    function appendBases() {
      if (signal.aborted || cursor >= rows.length) return;
      const batch = rows.slice(cursor, cursor + batchSize);
      cursor += batch.length;
      list.insertAdjacentHTML('beforeend', batch.map(r => {
        const b=bases.get(r.base);
        const variants = r.variants || [b];
        const isUnique = Boolean(r.key);
        const pressed = selected(r);
        let chip = '';
        if (!isUnique && variants.length > 1) {
          const tiers = variants.map(mapTier).filter(t => t > 0);
          if (tiers.length) {
            const minT = Math.min(...tiers), maxT = Math.max(...tiers);
            chip = `<span class="ib-tier-chip">${minT === maxT ? 'T' + minT : 'T' + minT + '–T' + maxT} · ×${variants.length}</span>`;
          } else {
            const lvls = variants.map(v => v.dropLevel);
            const minL = Math.min(...lvls), maxL = Math.max(...lvls);
            chip = `<span class="ib-tier-chip">${minL === maxL ? tr('ур.','lvl') + ' ' + minL : minL + '–' + maxL} · ×${variants.length}</span>`;
          }
        }
        return `<button class="ib-base-btn ${isUnique?'ib-unique':''}" data-base="${esc(b.id)}" data-key="${esc(r.key||'')}" aria-pressed="${pressed}">
          ${iconHtml(b, r.key || '', 24, isUnique)}
          <span class="ib-base-text">
            <span class="ib-base-top"><span class="ib-base-name">${esc(r.name)}</span>${chip}</span>
            <small>${esc(isUnique?b.name:b.class)} · ${tr('ур.','lvl')} ${b.dropLevel}</small>
          </span></button>`;
      }).join(''));
    }
    list.onscroll = () => {
      if (list.scrollTop + list.clientHeight >= list.scrollHeight - 240) appendBases();
    };
    const fresh = (base,unique='')=>({base,unique,rarity:unique?'unique':'rare',itemLevel:84,quality:0,states:[],mods:[],sockets:'',free:false,seed:Math.floor(Math.random()*2147483647)});
    function actions() {
      const imp = find('[data-import]');
      if (imp) imp.hidden = !item;
      find('[data-save]').disabled=busy||pending||!item;
      find('[data-copy]').disabled=busy||pending||!current;
      const targetSel = find('[data-target]');
      const giveBtn = find('[data-give]');
      giveBtn.disabled=busy||pending||!item||!targetSel.value;
      const targetName = targetSel.value ? (targetSel.selectedOptions?.[0]?.textContent || '').split('·')[0].trim() : '';
      giveBtn.textContent = targetName ? `${tr('Выдать: ','Give to ')}${targetName}` : tr('Выдать персонажу','Give to character');
    }
    async function load(next,initial=false,entry=null,importLines=null) {
      const version=++revision;
      busy=true; actions(); status('');
      find('.ib-edit').textContent=loading;
      find('.ib-tip').textContent='';
      const query=new URLSearchParams({base:next.base,states:next.states.join(','),unique:next.unique||'',seed:next.seed});
      const res=await apiRequest('/api/builder/options?'+query,{signal},()=>version===revision);
      if(signal.aborted || version!==revision) return;
      if(!res.ok || !bases.has(next.base)){find('.ib-edit').textContent=error;return;}
      options=new Map(res.data.options.map(m=>[m.id,m]));
      item=next;
      if(initial) item.mods=res.data.initial;
      if(entry!==null) {current=entry.id; label=entry.label||'';}
      find('[data-label]').value=label;
      if(importLines) matchMods(importLines);
      busy=false;
      updateSelection(); editor(); library();
    }
    function library(){
      find('.ib-library').innerHTML=catalog.library.map(x=>`<div class="ib-row">
        <button class="btn" data-load="${x.id}" aria-pressed="${current===x.id}">${esc(x.label)}</button>
        <button class="btn sm" data-delete="${x.id}" title="${tr('Удалить','Delete')}">×</button></div>`).join('')||tr('Шаблонов пока нет','No saved items');
    }
    const count = a=>item.mods.filter(m=>m.section==='explicit' && options.get(m.id)?.affix===a).length;
    const cap = ()=>item.free?48:({normal:0,magic:1,rare:3,unique:3})[item.rarity];
    const blocked = m=>!item.free && (m.level>item.itemLevel && ['prefix','suffix','crafted'].includes(m.kind)
      || [1,2].includes(m.affix) && count(m.affix)>=cap()
      || item.mods.some(x=>options.get(x.id)?.family===m.family));
    const section = m=>m.kind==='enchant'?'enchant':['implicit','corruption'].includes(m.kind)?'implicit':'explicit';
    function modList(){
      const kind=find('select[data-kind]').value, query=find('[data-mod-search]').value.toLowerCase();
      const seen=new Set();
      find('.ib-pool').innerHTML=[...options.values()].filter(m=>{
        if(m.kind!==kind || ![m.text,m.id,m.name,m.family].join(' ').toLowerCase().includes(query))return false;
        if(!item.free && m.level>item.itemLevel && ['prefix','suffix','crafted'].includes(kind))return false;
        if(find('[data-best]').checked && seen.has(m.family))return false;
        seen.add(m.family);return true;
      }).map(m=>`<button data-add="${esc(m.id)}" title="${esc(m.id)}" ${blocked(m)?'disabled':''}>
        <b>T${m.tier}</b> ${esc(m.text)}<small>${esc(m.name||m.id)} · ilvl ${m.level} · ${esc(m.family)}</small></button>`).join('') || tr('Нет доступных свойств','No matching modifiers');
    }
    function sockets(edit){
      let i=0, linked=false, html='';
      for(const c of item.sockets){
        if(c===' '){linked=false;continue;}
        if(i) html+=edit?`<button class="ib-link" data-link="${i}" title="${tr('Связь','Link')}">${linked?'━':'┄'}</button>`:linked?'━':'　';
        html+=edit?`<select data-color="${i}" class="ib-${c}">${[...'RGBWA'].map(k=>`<option ${k===c?'selected':''}>${k}</option>`).join('')}</select>`:`<b class="ib-${c}">${c}</b>`;
        i++;linked=true;
      }
      return html;
    }
    function preview(){
      const ticket=++previewVersion, version=revision;
      const valid=()=>!signal.aborted && ticket===previewVersion && version===revision;
      clearTimeout(previewTimer);
      pending=true;actions();
      const tip=find('.ib-tip');
      if([1,2].some(a=>count(a)>cap())) {tip.textContent=tr('Превышен лимит свойств','Affix limit exceeded');return;}
      previewTimer=setTimeout(async()=>{
        const res=await post('preview',{item},valid);
        if(!valid())return;
        if(!res.ok){tip.textContent=error;return;}
        const b=bases.get(item.base),{name,lines}=res.data;
        tip.dataset.rarity=item.rarity;
        tip.innerHTML=`<strong>${name?esc(name)+'<br>':''}${esc(b.name)}</strong>
          <div class="ib-tip-art-row">${iconHtml(b, item.unique || '', 48, item.rarity==='unique', 'ib-tip-ico')}</div>
          <div>${esc(b.class)} · ${level} ${item.itemLevel}${item.quality?' · '+quality+' +'+item.quality+'%':''}</div>
          ${item.sockets?`<div class="ib-sockets">${sockets(false)}</div>`:''}
          ${['enchant','implicit','explicit'].map(k=>lines.filter(l=>l.section===k).map(l=>esc(l.text)).join('<br>')).filter(Boolean).map(s=>`<div class="ib-lines">${s}</div>`).join('')}
          ${item.states.length?`<div>${item.states.map(s=>`<span class="ib-${s}">${influences[s]?'◆ ':''}${states[s]}</span>`).join(' · ')}</div>`:''}`;
        pending=false;actions();
      },110);
    }
    function slider(key,title,value,min,max) {
      return `<div class="ib-range"><span>${esc(title)}</span>
        <input aria-label="${esc(title)}" type="range" data-field="${key}" min="${min}" max="${max}" value="${value}" ${min===max?'disabled':''}>
        <input aria-label="${esc(title)}" type="number" data-field="${key}" min="${min}" max="${max}" value="${value}"></div>`;
    }
    function mods(){
      find('.ib-count').textContent=[1,2].map(a=>(a===1?kinds.prefix:kinds.suffix)+' '+count(a)+'/'+cap()).join(' · ');
      find('.ib-selected').innerHTML=item.mods.map((x,i)=>{
        const m=options.get(x.id);
        return `<div><div class="ib-row"><span>${m?'T'+m.tier+' · '+esc(m.text):esc(x.id)}</span><button class="btn sm" data-remove="${i}">×</button></div>
          ${m?m.stats.map((s,j)=>slider(i+'-'+j,s.min+' … '+s.max,x.values[j],Math.min(s.min,s.max),Math.max(s.min,s.max))).join(''):''}</div>`;
      }).join('');
      modList(); preview();
    }
    function editor() {
      const b=bases.get(item.base), uniques=catalog.uniques.filter(u=>u.base===b.id);
      const siblings = groupsByKey.get(`${b.class}|${b.name}`) || [b];
      const n=item.sockets.replaceAll(' ','').length;
      const variantHtml = siblings.length > 1 ? `<div class="ib-variant-row"><span>${tr('Вариант / тир базы','Base variant / tier')}</span>
        <select data-base-variant>${siblings.map(v => {
          const t = mapTier(v);
          const lbl = t > 0 ? `T${t} · ${tr('ур.','lvl')} ${v.dropLevel}` : `${tr('ур.','lvl')} ${v.dropLevel} · ${v.id.split('/').pop()}`;
          return opt(v.id, lbl);
        }).join('')}</select></div>` : '';
      find('.ib-edit').innerHTML=`<div class="ib-row"><h3>${esc(b.name)}</h3>
        <select data-rarity>${choices(rarities)}</select></div>
        ${variantHtml}
        ${item.rarity==='unique'?`<select data-unique>${uniques.map(u=>opt(u.key,u.name)).join('')}</select>`:''}
        ${slider('itemLevel',level,item.itemLevel,1,100)}
        ${b.quality?slider('quality',quality+' %',item.quality,0,30):''}
        <div class="ib-flags">${Object.entries(states).map(([k,v])=>`<button class="btn sm" data-state="${k}" aria-pressed="${item.states.includes(k)}"
          ${influences[k] && !item.states.includes(k) && item.states.filter(s=>influences[s]).length>=2?'disabled':''}>${v}</button>`).join('')}</div>
        ${b.sockets?`<div class="ib-row"><label>${tr('Гнёзда','Sockets')} <select data-slots>${Array.from({length:b.sockets+1},(_,i)=>opt(i,i)).join('')}</select></label>
          <div class="ib-sockets">${sockets(true)}</div></div>`:''}
        <div class="ib-row"><small class="ib-count"></small><label><input data-free type="checkbox" ${item.free?'checked':''}> ${tr('Свободный режим админа','Admin free mode')}</label></div>
        <div class="ib-selected"></div>
        <div class="ib-row"><select data-kind>${choices(kinds)}</select><input type="search" class="input" data-mod-search placeholder="${tr('Поиск свойств','Search modifiers')}"></div>
        <label><input type="checkbox" data-best checked> ${tr('Только лучший доступный тир','Best available tier only')}</label>
        <div class="ib-pool"></div>`;
      find('[data-rarity]').value=item.rarity;
      find('[data-rarity] option[value=unique]').disabled=!uniques.length;
      if(find('[data-base-variant]')) find('[data-base-variant]').value=item.base;
      if(find('[data-unique]')) find('[data-unique]').value=item.unique;
      if(b.sockets)find('[data-slots]').value=n;
      mods();
    }
    const edit=find('.ib-edit');
    edit.oninput=e=>{
      const el=e.target,key=el.dataset.field;
      if(el.hasAttribute('data-mod-search'))modList();
      if(!key||!el.value||!el.validity.valid)return;
      const [i,j]=key.split('-');
      if(j===undefined)item[key]=+el.value;
      else item.mods[i].values[j]=+el.value;
      all(`[data-field="${key}"]`).forEach(n=>{if(n!==el)n.value=el.value;});
      if(key==='itemLevel')modList();
      preview();
    };
    edit.onchange=e=>{
      const el=e.target, d=el.dataset;
      if(d.field && (!el.value||!el.validity.valid)) {el.value=find(`input[type=range][data-field="${d.field}"]`).value;return;}
      if('rarity' in d){
        const next={...item,rarity:el.value,unique:''};
        if(next.rarity==='unique')next.unique=catalog.uniques.find(u=>u.base===item.base).key;
        if(next.unique||item.unique)return load(next,true);
        item=next;mods();return;
      }
      if('baseVariant' in d)return load({...item,base:el.value},true);
      if('unique' in d)return load({...item,unique:el.value},true);
      if('slots' in d){
        const n=+el.value;
        let layout=item.sockets;
        while(layout.replaceAll(' ','').length>n)layout=layout.slice(0,-1).trim();
        item.sockets=layout+'R'.repeat(n-layout.replaceAll(' ','').length);
        editor();
      }
      if('color' in d){
        let k=0;
        item.sockets=item.sockets.replace(/[RGBWA]/g,c=>k++===+d.color?el.value:c);
        editor();
      }
      if('kind' in d || 'best' in d)modList();
      if('free' in d){item.free=el.checked;mods();}
    };
    edit.onclick=e=>{
      const d=e.target.closest('button')?.dataset;
      if(!d)return;
      if(d.quickBase){load(fresh(d.quickBase),true,{});return;}
      if('qsImport' in d){find('dialog').showModal();find('textarea').focus();return;}
      if(d.state){
        const values=new Set(item.states);
        if(!values.delete(d.state))values.add(d.state);
        const next={...item,states:[...values]};
        if(influences[d.state])return load(next);
        item=next;editor();
      }
      if(d.link){
        let k=0;
        item.sockets=item.sockets.replace(/ ?[RGBWA]/g,s=>k++===+d.link?(s.length===1?' '+s:s.trim()):s);
        editor();
      }
      if(d.add){
        const m=options.get(d.add);
        if(blocked(m)||item.mods.length>=48)return;
        item.mods.push({id:m.id,section:section(m),values:m.stats.map(s=>s.max)});
        if(m.kind==='corruption'&&!item.states.includes('corrupted')){item.states.push('corrupted');editor();}
        else mods();
      }
      if(d.remove!==undefined){item.mods.splice(+d.remove,1);mods();}
    };
    find('[data-class]').onchange = listBases;
    find('[data-search]').oninput = () => {
      clearTimeout(searchTimer);
      searchTimer = setTimeout(listBases, 120);
    };
    find('[data-reload]').onclick = async e => {
      const btn = e.currentTarget, active = signal;
      btn.disabled = true;
      const response = await apiRequest('/api/builder/refresh', {signal:active});
      if (active.aborted) return;
      btn.disabled = false;
      if (!response.ok) return;
      targets.splice(0, targets.length, ...response.data.targets);
      catalog.library = response.data.catalog.library;
      find('[data-target]').innerHTML = targetOptions();
      library();
      actions();
    };
    find('[data-tier-bar]').onclick = e => {
      const btn = e.target.closest('button[data-tier]');
      if (!btn) return;
      mapTierRange = btn.dataset.tier;
      all('[data-tier-bar] button').forEach(b => b.classList.toggle('active', b === btn));
      listBases();
    };
    find('.ib-bases').onclick=e=>{
      const d=e.target.closest('button')?.dataset;
      if(d)load(fresh(d.base,d.key),true,{});
    };
    find('[data-target]').onchange=actions;
    find('[data-label]').oninput=e=>label=e.target.value;
    async function submit(op,payload){
      if(busy)return;
      busy=true;actions();status(loading);
      const version=revision;
      try{
        const res=await post(op,payload);
        if(res.ok && res.data.library) {
          catalog.library=res.data.library;
          if(signal.aborted || version!==revision) mounted?.refreshLibrary();
        }
        if(signal.aborted || version!==revision)return;
        if(!res.ok){status(error);return;}
        if(op==='give'){
          const msg = res.data.status==='delivered'?tr('Предмет выдан','Item delivered'):tr('В очереди. Получение в игре через /bs_claim','Queued. Use /bs_claim in game');
          status(msg);
          toast(msg, 'ok');
          return;
        }
        if(op==='save'){
          current=catalog.library[0].id;label=catalog.library[0].label;
          find('[data-label]').value=label;
        }else if(payload.id===current)current=undefined;
        const msg = op==='save'?tr('Сохранено','Saved'):tr('Удалено','Deleted');
        status(msg);
        toast(msg, 'ok');
        library();
      }finally{busy=false;if(!signal.aborted && version===revision)actions();}
    }
    find('[data-save]').onclick=()=>submit('save',{id:current,label,item});
    find('[data-copy]').onclick=()=>submit('save',{label:(label+' · '+tr('копия','copy')).slice(0,120),item});
    find('[data-give]').onclick=async ()=>{
      const p=targets[find('[data-target]').value];
      if(p && await bsConfirm(tr('Выдать предмет','Give item to')+' '+p.name+'?', { danger: false }))submit('give',{item,character:p.name,account:p.account});
    };
    find('.ib-library').onclick=async e=>{
      const d=e.target.closest('button')?.dataset;
      if(d?.load){
        const entry=catalog.library.find(x=>x.id===d.load);
        load(structuredClone(entry.item),false,entry);
      }
      if(d?.delete && await bsConfirm(tr('Удалить шаблон?','Delete template?')))submit('delete',{id:d.delete});
    };
    function matchMods(lines){
      const normalize=s=>s.toLowerCase().replace(/\(-?\d+(?:\.\d+)?[–-]-?\d+(?:\.\d+)?\)/g,'#')
        .replace(/[+-]?\d+(?:\.\d+)?/g,'#').replace(/[+\s]/g,'');
      let matched=0;
      for(const raw of lines){
        const tag=raw.match(/\s*\((implicit|crafted|enchant|fractured|crucible|собственное|создано)\)$/i)?.[1]?.toLowerCase();
        const text=raw.replace(/\{[^}]*\}/g,'').replace(/\s*\((implicit|crafted|enchant|fractured|crucible|собственное|создано)\)$/i,'').trim();
        if(!text||text.includes(':')||!/\d/.test(text))continue;
        const values=(text.match(/-?\d+(?:\.\d+)?/g)||[]).map(Number);
        const matches=o=>normalize(o.text)===normalize(text) && o.stats.length===values.length &&
          o.stats.every((s,j)=>Number.isInteger(values[j])&&values[j]>=Math.min(s.min,s.max)&&values[j]<=Math.max(s.min,s.max)) &&
          (item.mods.some(x=>x.id===o.id)||!blocked(o));
        const kindOk=o=>!tag || (['implicit','собственное'].includes(tag)?['implicit','corruption'].includes(o.kind):
          ['crafted','создано'].includes(tag)?o.kind==='crafted':tag==='enchant'?o.kind==='enchant':true);
        const m=[...options.values()].find(o=>kindOk(o)&&matches(o)) || [...options.values()].find(matches);
        if(!m)continue;
        const existing=item.mods.find(x=>x.id===m.id);
        if(existing)existing.values=values;
        else item.mods.push({id:m.id,section:section(m),values});
        matched++;
      }
      status(tr('Распознано строк свойств','Matched modifier lines')+' · '+matched+'. '+tr('Проверьте сборку перед выдачей.','Review before delivery.'));
    }
    function parse(){
      const lines=find('textarea').value.split(/\r?\n/).map(s=>s.trim()).filter(Boolean);
      const field=re=>lines.find(s=>re.test(s))?.split(':').slice(1).join(':').trim()||'';
      const unique=catalog.uniques.find(u=>lines.includes(u.name)&&bases.has(u.base));
      const b=unique?bases.get(unique.base):catalog.bases.find(b=>lines.includes(b.name)) ||
        catalog.bases.filter(b=>lines.slice(0,4).some(s=>s.includes(b.name))).sort((a,b)=>b.name.length-a.name.length)[0];
      find('dialog').close();
      if(!b){status(tr('База не найдена. Вставьте название базы на английском.','Base not found. Include the English base name.'));return;}
      const d=fresh(b.id,unique?.key);
      const rarity=field(/^(rarity|редкость):/i);
      if(!unique)d.rarity=/magic|волшеб/i.test(rarity)?'magic':/normal|обыч/i.test(rarity)?'normal':'rare';
      d.itemLevel=Math.max(1,Math.min(100,parseInt(field(/^(item level|уровень предмета):/i))||84));
      if(b.quality)d.quality=Math.min(30,Math.abs(parseInt(field(/^(quality|качество):/i))||0));
      const sockets=field(/^(sockets|гн[её]зда):/i).toUpperCase().replace(/-/g,'').replace(/\s+/g,' ');
      if(/^[RGBWA ]*$/.test(sockets)&&sockets.replaceAll(' ','').length<=b.sockets)d.sockets=sockets;
      for(const [k,v] of Object.entries(states)){
        if(lines.some(s=>[k,k+' item',v.toLowerCase(),v.toLowerCase()+' item'].includes(s.toLowerCase())))d.states.push(k);
      }
      load(d,true,{},lines);
    }
    function renderQuickStart() {
      const pick = (...names) => {
        for (const nm of names) {
          const found = catalog.bases.find(b => b.name === nm);
          if (found) return found;
        }
        return null;
      };
      const picked = [
        pick('Heavy Belt', 'Stygian Vise', 'Leather Belt'),
        pick('Amethyst Ring', 'Diamond Ring', 'Shadowed Ring', 'Two-Stone Ring'),
        pick('Vaal Regalia', 'Astral Plate', 'Sadist Garb', 'Simple Robe')
      ].filter(Boolean);
      for (const b of catalog.bases) {
        if (picked.length >= 3) break;
        if (!picked.some(x => x.id === b.id)) picked.push(b);
      }
      edit.innerHTML = `<div class="ib-quickstart">
        <div class="ib-qs-head">
          <span class="ib-qs-badge" aria-hidden="true">${BS_ICO_SVG.item}</span>
          <div>
            <h3>${tr('Быстрый старт конструктора','Item Builder Quick Start')}</h3>
            <p>${tr('Выберите базу слева, начните с популярной заготовки ниже или импортируйте предмет из PoB / игры.','Choose a base on the left, start from a popular base below, or import an item from PoB / game.')}</p>
          </div>
        </div>
        <div class="ib-qs-presets">
          ${picked.map(b => `<button type="button" class="ib-qs-btn" data-quick-base="${esc(b.id)}">
            ${iconHtml(b, '', 24, false)}
            <span class="ib-qs-btn-text"><strong>${esc(b.name)}</strong><small>${esc(b.class)} · ilvl 84</small></span>
          </button>`).join('')}
        </div>
        <div class="ib-qs-foot">
          <span>${tr('Поддерживается Ctrl+V из Path of Building и клиента PoE','Supports Ctrl+V from Path of Building and PoE client')}</span>
          <button type="button" class="btn sm primary" data-qs-import>${importTitle}</button>
        </div>
      </div>`;
      actions();
    }
    find('[data-import]').onclick=()=>{find('dialog').showModal();find('textarea').focus();};
    find('[data-cancel]').onclick=()=>find('dialog').close();
    find('[data-parse]').onclick=parse;
    function bindLifetime() {
      signal.addEventListener('abort', () => {
        clearTimeout(searchTimer);
        clearTimeout(previewTimer);
        ++previewVersion;
      }, {once:true});
    }
    bindLifetime();
    mounted = {
      language,
      refreshLibrary() { if (!signal.aborted) library(); },
      resume(next) {
        if (busy) return false;
        signal = next;
        bindLifetime();
        syncArt();
        find('[data-reload]').disabled = false;
        if (lastQuery !== find('[data-search]').value) listBases();
        if (pending && item) preview();
        library();
        return true;
      }
    };
    listBases();library();actions();
    if(item)await load(item);
    else renderQuickStart();
  };
})();
