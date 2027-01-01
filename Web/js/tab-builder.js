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
    if (!window.bsBuilderRequest && mounted?.language === language && mounted.resume(signal)) return;
    mounted = null;
    const tr = (ru,en) => language === 'ru' ? ru : en;
    const loading = tr('Загрузка…','Loading…');
    const error = tr('Не удалось выполнить запрос. Проверьте предмет и подключение.','Request failed. Check the item and connection.');
    const explain = res => ({
      preview_required: tr('Результат изменился. Проверьте новый предпросмотр.', 'The result changed. Review the new preview.'),
      local_only: tr('Выдача доступна только на сервере.', 'Item delivery requires local admin access.'),
      invalid_design: tr('Проверьте базу, свойства и гнёзда предмета.', 'Check the base, modifiers and socket layout.'),
      affix_limit: tr('Превышен лимит свойств класса.', 'Class affix limit exceeded.'),
      foulborn_pair: tr('Нет подходящей пары Foulborn.', 'No matching Foulborn pair.')
    })[res.code] || error;
    const rarities = {normal:tr('Обычный','Normal'), magic:tr('Волшебный','Magic'), rare:tr('Редкий','Rare'), unique:tr('Уникальный','Unique')};
    const kinds = {prefix:tr('Префиксы','Prefixes'), suffix:tr('Суффиксы','Suffixes'), implicit:tr('Собственные','Implicits'),
      crafted:tr('Крафт','Crafted'), enchant:tr('Чары','Enchants'), corruption:tr('Осквернения','Corruptions'), unique:rarities.unique,
      essence:tr('Сущности','Essence'), beastcraft:tr('Бестиарий','Beastcraft'), incursion:tr('Храм','Incursion'),
      veiled:tr('Завуалированные','Veiled'), delve:tr('Спуск','Delve'), recombinator:tr('Рекомбинатор','Recombinator'),
      elevated:tr('Возвышенные','Elevated'), synthesis:tr('Синтез','Synthesis')};
    const flags = {corrupted:tr('Осквернён','Corrupted'),split:tr('Расколот','Split'),synthesised:tr('Синтезирован','Synthesised'),mirrored:tr('Отражён','Mirrored')};
    const influences = {shaper:tr('Создатель','Shaper'),elder:tr('Древний','Elder'),crusader:tr('Крестоносец','Crusader'),
      redeemer:tr('Избавительница','Redeemer'),hunter:tr('Охотник','Hunter'),warlord:tr('Вождь','Warlord')};
    const states = {...flags,...influences};
    const el = (tag, attrs = {}, ...children) => {
      const element = document.createElement(tag);
      for (const [name, value] of Object.entries(attrs)) {
        if (value !== false && value != null) element.setAttribute(name, value === true ? '' : String(value));
      }
      element.append(...children);
      return element;
    };
    const block = (cls, ...nodes) => el('div', { class:cls }, ...nodes);
    const opt = (value,text) => new Option(text, value);
    const choices = obj => Object.entries(obj).map(([k,v]) => opt(k,v));
    const title = text => el('h3', {}, text);
    const button = (key, text, cls='btn', value='') => el('button', {type:'button', class:cls, ['data-'+key]:value}, text);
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
    const targetOptions = () => [opt('',tr('Выберите персонажа','Select character')),
      ...targets.map((p,i)=>opt(i,p.name+' · '+(p.online?tr('в игре','online'):tr('офлайн','offline'))))];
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
    const icon = (b, uniqueKey, size, isUnique, extra = '') => {
      const art = baseArt(b, uniqueKey);
      const frame = window.bsSprites.frame(art, { kind: isUnique ? 'unique' : 'item', size });
      frame.classList.add('ib-ico-frame', 'ib-ico-' + size);
      if (isUnique) frame.classList.add('is-unique');
      if (extra) frame.classList.add(extra);
      return frame;
    };
    let contract = {}, previewId;
    let options = new Map(), busy = false, pending = false, previewVersion = 0, mapTierRange = 'all';
    const find = selector => root.querySelector(selector);
    const all = selector => root.querySelectorAll(selector);
    const post = (op,payload,valid) => apiRequest('/api/builder/'+op,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(payload)},valid);
    const tierBar = block('ib-tier-bar hidden',
      ...['all','1-5','6-10','11-16'].map(k => button('tier', k === 'all' ? tr('Все тиры','All tiers') : 'T'+k,
        k === 'all' ? 'pill active' : 'pill', k)));
    tierBar.dataset.tierBar = '';
    const source = block('card ib-source',title(tr('База предмета','Item base')),
      el('select',{'data-class':'','aria-label':tr('Категория','Category')},opt('',tr('Все категории','All categories')),
        ...classes.map(c=>opt(c,formatClassLabel(c)))),tierBar,
      el('input',{class:'input',type:'search','data-search':'',placeholder:tr('Поиск базы или уника','Search bases or uniques')}),
      block('ib-bases'));
    const delivery = block('ib-delivery',title(tr('Получатель','Recipient')),
      el('select',{'data-target':'','aria-label':tr('Персонаж','Character')}, ...targetOptions()),
      button('reload', tr('Обновить персонажей и библиотеку','Refresh characters and library'),'btn sm'),
      button('give',tr('Выдать персонажу','Give to character'),'btn primary'));
    const side = block('card ib-side',
      block('ib-row', title(tr('Предпросмотр','Preview')),button('import',importTitle,'btn sm')),
      block('ib-tip'), el('input',{type:'text',maxlength:120,'data-label':'',placeholder:tr('Название шаблона','Template name')}),
      block('ib-row',button('save',tr('Сохранить в библиотеку','Save to library')),button('copy',tr('Копия','Duplicate'))),
      delivery,el('output',{role:'status'}),title(tr('Библиотека','Library')),block('ib-library'));
    const dialog = el('dialog',{},title(importTitle),el('textarea',{rows:14,maxlength:32000,placeholder:'Ctrl+V'}),
      block('ib-row',button('parse',tr('Импортировать','Import'),'btn primary'),button('cancel',tr('Отмена','Cancel'))));
    root.replaceChildren(block('ib',source,block('card ib-edit'),side,dialog));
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
      list.append(...batch.map(r => {
        const b=bases.get(r.base);
        const variants=r.variants || [b], isUnique=Boolean(r.key);
        const top=el('span',{class:'ib-base-top'},el('span',{class:'ib-base-name'},r.name));
        if (!isUnique && variants.length > 1) {
          const tiers = variants.map(mapTier).filter(t => t > 0);
          const levels = tiers.length ? tiers : variants.map(v => v.dropLevel);
          const a = Math.min(...levels), z = Math.max(...levels);
          const prefix = tiers.length ? 'T' : tr('ур. ', 'lvl ');
          top.append(el('span',{class:'ib-tier-chip'},prefix + a + (a===z ? '' : '–' + (tiers.length ? 'T' : '') + z) + ' · ×' + variants.length));
        }
        return el('button',{class:'ib-base-btn' + (isUnique ? ' ib-unique' : ''),type:'button','data-base':b.id,
          'data-key':r.key || '', 'aria-pressed':String(selected(r))},icon(b,r.key,24,isUnique),
          el('span',{class:'ib-base-text'},top,el('small',{},(isUnique?b.name:formatClassLabel(b.class)) + ' · ' + tr('ур.','lvl') + ' ' + b.dropLevel)));
      }));
    }
    list.onscroll = () => {
      if (list.scrollTop + list.clientHeight >= list.scrollHeight - 240) appendBases();
    };
    const fresh = (base,unique='')=>({base,unique,rarity:unique?'unique':'rare',itemLevel:84,quality:0,states:[],mods:[],sockets:'',free:false,seed:Math.floor(Math.random()*2147483647)});
    function actions() {
      const imp = find('[data-import]');
      if (imp) imp.hidden = !item;
      find('[data-save]').disabled=busy||pending||!item||!previewId;
      find('[data-copy]').disabled=busy||pending||!current||!previewId;
      const targetSel = find('[data-target]');
      const giveBtn = find('[data-give]');
      giveBtn.disabled=busy||pending||!item||!targetSel.value||!previewId;
      const targetName = targetSel.value ? (targetSel.selectedOptions?.[0]?.textContent || '').split('·')[0].trim() : '';
      giveBtn.textContent = targetName ? `${tr('Выдать: ','Give to ')}${targetName}` : tr('Выдать персонажу','Give to character');
    }
    async function load(next,initial=false,entry=null,importLines=null) {
      const version=++revision;
      previewId=null;
      busy=true; actions(); status('');
      find('.ib-edit').textContent=loading;
      find('.ib-tip').textContent='';
      const query=new URLSearchParams({base:next.base,states:next.states.join(','),unique:next.unique||'',seed:next.seed,foulborn:next.foulborn?'1':'0'});
      const res=await apiRequest('/api/builder/options?'+query,{signal},()=>version===revision);
      if(signal.aborted || version!==revision) return;
      if(!res.ok || !bases.has(next.base)){
        busy=false;pending=false;actions();
        find('.ib-edit').textContent=next.foulborn?tr('Для этой базы нет активной пары Foulborn.','No active Foulborn pair for this base.'):error;
        if(next.foulborn){
          const fallback=button('plain',tr('Открыть оригинал','Open original'));
          fallback.onclick=()=>load({...next,foulborn:false},true,entry);
          find('.ib-edit').append(fallback);
        }
        return;
      }
      contract=res.data;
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
      const list=find('.ib-library');
      list.replaceChildren(...catalog.library.map(x=>{
        const open=button('load',x.label,'btn',x.id);
        open.setAttribute('aria-pressed',String(current===x.id));
        const del=button('delete','×','btn sm',x.id);
        del.title=tr('Удалить','Delete');
        return block('ib-row',open,del);
      }));
      if(!catalog.library.length)list.textContent=tr('Шаблонов пока нет','No saved items');
    }
    const count = a=>item.mods.filter(m=>m.section==='explicit' && options.get(m.id)?.affix===a).length;
    const cap = a=>({normal:0,magic:1,rare:(a===1?contract.prefix:contract.suffix)??3,unique:48})[item.rarity];
    const blocked = m=>[1,2].includes(m.affix) && count(m.affix)>=cap(m.affix)
      || !item.free && (m.level>item.itemLevel && ['prefix','suffix','crafted'].includes(m.kind)
        || item.mods.some(x=>options.get(x.id)?.family===m.family));
    const section = m=>m.kind==='enchant'?'enchant':['implicit','corruption','synthesis'].includes(m.kind)?'implicit':'explicit';
    function modList(){
      const kind=find('select[data-kind]').value, query=find('[data-mod-search]').value.toLowerCase();
      const seen=new Set();
      const matches=[...options.values()].filter(m=>{
        if(m.kind!==kind || ![m.text,m.id,m.name,m.family].join(' ').toLowerCase().includes(query))return false;
        if(!item.free && m.level>item.itemLevel && ['prefix','suffix','crafted'].includes(kind))return false;
        if(find('[data-best]').checked && seen.has(m.family))return false;
        seen.add(m.family);return true;
      }).map(m=>el('button',{'data-add':m.id,title:m.id,disabled:blocked(m)},el('b',{},'T'+m.tier),' '+m.text,
        el('small',{},(m.name||m.id)+' · ilvl '+m.level+' · '+m.family)));
      const pool=find('.ib-pool');
      pool.replaceChildren(...matches);
      if(!matches.length)pool.textContent=tr('Нет доступных свойств','No matching modifiers');
    }
    function sockets(edit){
      let i=0, linked=false;
      const result=block('ib-sockets');
      for(const c of item.sockets){
        if(c===' '){linked=false;continue;}
        if(i) result.append(edit ? el('button',{class:'ib-link','data-link':i,title:tr('Связь','Link')},linked?'━':'┄') : linked?'━':'　');
        if(edit){
          const colors=el('select',{'data-color':i,class:'ib-'+c,'aria-label':tr('Гнездо ','Socket ')+(i+1)},
            ...[...'RGBWA'].map(k=>opt(k,k)));
          colors.value=c;
          result.append(colors);
        }else result.append(el('b',{class:'ib-'+c},c));
        i++;linked=true;
      }
      return result;
    }
    function preview(){
      const ticket=++previewVersion, version=revision;
      const valid=()=>!signal.aborted && ticket===previewVersion && version===revision;
      clearTimeout(previewTimer);
      pending=true;previewId=null;actions();
      const tip=find('.ib-tip');
      if([1,2].some(a=>count(a)>cap(a))) {tip.textContent=tr('Превышен лимит свойств','Affix limit exceeded');return;}
      previewTimer=setTimeout(async()=>{
        const res=await post('preview',{item},valid);
        if(!valid())return;
        if(!res.ok){tip.textContent=explain(res);return;}
        const b=bases.get(item.base),{name,lines}=res.data;
        tip.dataset.rarity=item.rarity;
        const head=el('strong',{});
        if(name)head.append(name,el('br'));
        head.append(b.name);
        tip.replaceChildren(head,block('ib-tip-art-row',icon(b,item.unique || '',48,item.rarity==='unique','ib-tip-ico')),
          block('',formatClassLabel(b.class)+' · '+level+' '+item.itemLevel+(item.quality?' · '+quality+' +'+item.quality+'%':'')));
        if(res.data.sockets?.length){
          const colors={Abyss:'A',Red:'R',Green:'G',Blue:'B',White:'W'};
          const actual=res.data.sockets.map(k=>colors[k]||k[0]).join('');
          if(actual===item.sockets.replaceAll(' ','')) tip.append(sockets(false));
          else tip.append(block('ib-sockets',...Array.from(actual,c=>el('b',{class:'ib-'+c},c))));
        }else if(item.sockets)tip.append(sockets(false));
        for(const section of ['enchant','implicit','explicit']){
          const rows=lines.filter(l=>l.section===section);
          if(rows.length)tip.append(block('ib-lines',...rows.map(r=>block('',r.text))));
        }
        const flags=[...item.states];
        if(res.data.mirrored && !flags.includes('mirrored'))flags.push('mirrored');
        if(res.data.foulborn)flags.push('foulborn');
        if(flags.length)tip.append(block('',...flags.map(k=>el('span',{class:'ib-'+k},(influences[k]?'◆ ':'')+(states[k]||'Foulborn')+' '))));
        previewId=res.data.previewId;
        pending=false;actions();
      },110);
    }
    function slider(key,title,value,min,max) {
      const attrs={'aria-label':title,'data-field':key,min,max,value};
      return block('ib-range',el('span',{},title),el('input',{...attrs,type:'range',disabled:min===max}),el('input',{...attrs,type:'number'}));
    }
    function mods(){
      find('.ib-count').textContent=item.unique ? tr('Свойства','Modifiers')+' · '+item.mods.length :
        [1,2].map(a=>(a===1?kinds.prefix:kinds.suffix)+' '+count(a)+'/'+cap(a)).join(' · ');
      find('.ib-selected').replaceChildren(...item.mods.map((x,i)=>{
        const m=options.get(x.id);
        const row=block('ib-row',el('span',{},m?'T'+m.tier+' · '+m.text:x.id),button('remove','×','btn sm',i));
        if(item.reflect && x.section==='explicit'){
          const negative=el('input',{type:'checkbox',checked:x.negative});
          negative.onchange=()=>{ x.negative=negative.checked;preview(); };
          row.append(el('label',{},negative,tr(' Инверсия',' Negative')));
        }
        return block('',row,...(m?.stats||[]).map((s,j)=>slider(i+'-'+j,s.min+' … '+s.max,x.values[j],Math.min(s.min,s.max),Math.max(s.min,s.max))));
      }));
      modList(); preview();
    }
    function tools(){
      const bar=block('ir-builder');
      const seed=el('input',{type:'number',min:0,max:2147483647,value:item.seed,required:true,'data-seed':''});
      seed.oninput=()=>{ ++previewVersion; previewId=null; pending=true; actions(); };
      seed.onchange=()=>{
        if(seed.reportValidity())load({...item,seed:seed.valueAsNumber},!!item.unique);
        else {seed.value=item.seed;preview();}
      };
      bar.append(el('label',{class:'ir-field'},tr('Зерно','Seed'),seed));
      if(item.unique){
        const mutate=el('input',{type:'checkbox',checked:item.foulborn,disabled:!contract.foulborn,'data-foulborn':''});
        mutate.onchange=()=>load({...item,foulborn:mutate.checked},true);
        bar.append(el('label',{class:'chk-label'},mutate,contract.foulborn?'Foulborn':tr('Нет пары Foulborn','No Foulborn pair')));
      }else if(item.rarity==='rare' && contract.reflect){
        const reflect=el('input',{type:'checkbox',checked:!!item.reflect,'data-reflect':''});
        reflect.onchange=()=>{
          item.reflect=reflect.checked?150:null;
          for(const m of item.mods)m.negative=false;
          editor();
        };
        bar.append(el('label',{class:'chk-label'},reflect,tr('Отражение','Reflection')));
        if(item.reflect)bar.append(slider('reflect',tr('Отражение, %','Reflection, %'),item.reflect,130,160));
      }
      return bar;
    }
    function editor() {
      const b=bases.get(item.base), uniques=catalog.uniques.filter(u=>u.base===b.id);
      const siblings = groupsByKey.get(b.class+'|'+b.name) || [b];
      const n=item.sockets.replaceAll(' ','').length;
      const rarity=el('select',{'data-rarity':'','aria-label':tr('Редкость','Rarity')},...choices(rarities));
      rarity.value=item.rarity;
      rarity.querySelector('option[value=unique]').disabled=!uniques.length;
      edit.replaceChildren(block('ib-row',title(b.name),rarity));
      if(siblings.length>1){
        const variant=el('select',{'data-base-variant':''},...siblings.map(v=>{
          const t=mapTier(v);
          return opt(v.id,(t>0?'T'+t+' · ':'')+tr('ур. ','lvl ')+v.dropLevel+(t?'':' · '+v.id.split('/').pop()));
        }));
        variant.value=b.id;
        edit.append(block('ib-variant-row',el('span',{},tr('Вариант / тир базы','Base variant / tier')),variant));
      }
      if(item.rarity==='unique'){
        const unique=el('select',{'data-unique':'','aria-label':rarities.unique},...uniques.map(u=>opt(u.key,u.name)));
        unique.value=item.unique;
        edit.append(unique);
      }
      edit.append(tools(),slider('itemLevel',level,item.itemLevel,1,100));
      if(b.quality)edit.append(slider('quality',quality+' %',item.quality,0,30));
      edit.append(block('ib-flags',...Object.entries(states).map(([k,v])=>{
        const flag=button('state',v,'btn sm',k);
        flag.setAttribute('aria-pressed',String(item.states.includes(k)));
        flag.disabled=!!influences[k] && !item.states.includes(k) && item.states.filter(s=>influences[s]).length>=2;
        return flag;
      })));
      if(b.sockets){
        const slots=el('select',{'data-slots':''},...Array.from({length:b.sockets+1},(_,i)=>opt(i,i)));
        slots.value=n;
        edit.append(block('ib-row',el('label',{},tr('Гнёзда ','Sockets '),slots),sockets(true)));
      }
      const kindsHere=Object.fromEntries(Object.entries(kinds).filter(([key])=>!contract.sources?.includes(key)
        || [...options.values()].some(m=>m.kind===key)));
      edit.append(block('ib-row',el('small',{class:'ib-count'}),el('label',{},el('input',{type:'checkbox','data-free':'',checked:item.free}),
        tr(' Игнорировать уровень и группы',' Ignore levels and families'))),
        block('ib-selected'),block('ib-row',el('select',{'data-kind':'','aria-label':tr('Источник','Source')},...choices(kindsHere)),
          el('input',{type:'search',class:'input','data-mod-search':'',placeholder:tr('Поиск свойств','Search modifiers')})),
        el('label',{},el('input',{type:'checkbox','data-best':'',checked:true}),tr(' Только лучший доступный тир',' Best available tier only')),
        block('ib-pool'));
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
        const next={...item,rarity:el.value,unique:'',reflect:null,foulborn:false,mods:item.mods.map(m=>({...m,negative:false}))};
        if(next.rarity==='unique')next.unique=catalog.uniques.find(u=>u.base===item.base).key;
        if(next.unique||item.unique)return load(next,true);
        item=next;editor();return;
      }
      if('baseVariant' in d)return load({...item,base:el.value},true);
      if('unique' in d)return load({...item,unique:el.value,foulborn:false},true);
      if('slots' in d){
        const n=+el.value;
        let layout=item.sockets;
        while(layout.replaceAll(' ','').length>n)layout=layout.slice(0,-1).trim();
        item.sockets=layout+(layout.endsWith('A') && n>layout.replaceAll(' ','').length?' ':'')+'R'.repeat(n-layout.replaceAll(' ','').length);
        editor();
      }
      if('color' in d){
        let k=0;
        item.sockets=item.sockets.replace(/[RGBWA]/g,c=>k++===+d.color?el.value:c)
          .replaceAll('A',' A ').trim().replace(/ +/g,' ');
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
      find('[data-target]').replaceChildren(...targetOptions());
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
        const res=await post(op,{...payload,previewId});
        if(res.ok && res.data.library) {
          catalog.library=res.data.library;
          if(signal.aborted || version!==revision) mounted?.refreshLibrary();
        }
        if(signal.aborted || version!==revision)return;
        if(!res.ok){status(explain(res));if(op!=='delete')preview();return;}
        if(op==='give'){
          preview();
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
      const choices=picked.map(b=>el('button',{class:'ib-qs-btn','data-quick-base':b.id,type:'button'},
        icon(b,'',24,false),el('span',{class:'ib-qs-btn-text'},el('strong',{},b.name),el('small',{},formatClassLabel(b.class)+' · ilvl 84'))));
      edit.replaceChildren(block('ib-quickstart',block('ib-qs-head',
        el('span',{class:'ib-qs-badge','aria-hidden':'true'},window.bsSprites.glyph('item')),
        block('',title(tr('Быстрый старт конструктора','Item Builder Quick Start')),
          el('p',{},tr('Выберите базу слева, начните с заготовки или импортируйте предмет из PoB или игры.',
            'Choose a base on the left, start from a popular base below, or import an item from PoB or the game.')))),
        block('ib-qs-presets',...choices),
        block('ib-qs-foot',el('span',{},tr('Поддерживается Ctrl+V из Path of Building и клиента PoE','Supports Ctrl+V from Path of Building and PoE client')),
          button('qs-import',importTitle,'btn sm primary'))));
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
    const request=window.bsBuilderRequest;
    if(request){
      delete window.bsBuilderRequest;
      await load({...fresh(request.base,request.key),foulborn:request.foulborn},true,{});
    }else if(item)await load(item);
    else renderQuickStart();
  };
})();
