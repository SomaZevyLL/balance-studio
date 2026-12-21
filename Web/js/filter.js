'use strict';
(function(){
window.filterStudio=async (host,lang,request,signal)=>{
  let draft;
  const t=(ru,en)=>lang==='ru'?ru:en;
  const root=document.createElement('div');
  root.className='lf';
  host.replaceChildren(root);
  const el=(tag,cls,...kids)=>{
    const node=document.createElement(tag);
    node.className=cls;
    node.append(...kids.filter(x=>x!=null));
    return node;
  };
  const row=(...kids)=>el('div','lf-row',...kids);
  const card=(...kids)=>el('div','lf-card',...kids);
  const note=x=>el('small','',x);
  const label=(text,input)=>el('label','',text,input);
  const button=(text,fn,cls='')=>{
    const b=el('button',cls,text);
    b.type='button'; b.onclick=fn; return b;
  };
  const input=(type,value,fn,attrs={})=>{
    const n=Object.assign(el('input',''),{type},attrs);
    if(type==='checkbox') n.checked=value; else n.value=value;
    n.oninput=()=>fn(type==='checkbox'?n.checked:['number','range'].includes(type)?+n.value:n.value);
    return n;
  };
  const select=(options,value,fn,names=options)=>{
    const n=el('select','');
    options.forEach((v,i)=>n.add(new Option(names[i],v)));
    n.value=value;
    n.onchange=()=>fn(options[n.selectedIndex]);
    return n;
  };
  const indexed=(names,v,fn)=>select(names.map((_,i)=>i),v,fn,names);
  const status=el('output','');
  const body=el('div','lf-body');
  const msg=t('Проверьте настройки, синтаксис фильтра и доступность сервера.','Check settings, filter syntax and server availability.');
  const call=async(op,args={},done)=>{
    status.textContent=t('Загрузка…','Loading…');
    try {
      if(root.querySelector('dialog output'))root.querySelector('dialog output').textContent='';
      const result=await request('/api/filter/'+op,op==='catalog'?{}:{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({config:draft,...args})});
      if(signal?.aborted || !root.isConnected)return;
      if(!result.ok) throw Error(msg);
      status.textContent='';
      done(result.data);
    } catch { if(signal?.aborted || !root.isConnected)return; status.textContent=msg;const feedback=root.querySelector('dialog output');if(feedback)feedback.textContent=msg; }
  };
  root.append(status);
  await call('catalog',{},data=>{
    if(!root.isConnected) return;
    function setCatalog(next){
      data=next;
      data.stock=data.stockRefs.map(r=>typeof r==='number'?data.rows[r]:r);
    }
    setCatalog(data);
    const tierName=i=>i===11?t('Выкл','Off'):i>6?t('Запасы ','Supplies ')+(i-6):'T'+i;
    const badge=r=>r?.tierShifted?el('span','lf-shift',tierName(r.baseTier)+' → '+tierName(r.effectiveTier)):null;
    const rgba=a=>`rgba(${a.slice(0,3)},${a[3]/255})`;
    function plate(text,s,fn,hidden=false,extraCls=''){
      const symbols=['●','◆','⬢','■','★','▲','✚','☾','♦','◇','⬟','⬟'];
      const icon=el('span','',s.icon?symbols[data.shapes.indexOf(s.shape)]:'');
      Object.assign(icon.style,{color:s.icon,fontSize:(15-3*s.size)+'px'});
      const b=button('',fn,'lf-drop'+(hidden?' lf-hidden':'')+(extraCls?' '+extraCls:''));
      b.title=text;
      b.append(icon,el('span','lf-text',text));
      Object.assign(b.style,{color:rgba(s.text),background:rgba(s.background),borderColor:rgba(s.border),fontSize:Math.round(12+(s.font-18)*10/27)+'px'});
      if(s.beam&&!extraCls.includes('lf-empty-plate')){b.style.setProperty('--beam',s.beam);b.dataset.beam=s.beam;}
      return b;
    }
    function download(text,name='LocalExile_Studio.filter'){
      const link=el('a','');
      link.href=URL.createObjectURL(new Blob([text],{type:'text/plain'}));link.download=name;
      link.click();setTimeout(()=>URL.revokeObjectURL(link.href),5000);
    }
    const storage='bs.filter.profiles.v2';
    const subKey=document.getElementById('studioHeader')?'bs_admin_subtabs':'bs_portal_subtabs';
    const fresh=()=>({name:t('Мой фильтр','My filter'),config:structuredClone(data.config)});
    let state;
    try { state=JSON.parse(window.bsStorage.get(storage)); } catch {}
    if(!state?.profiles?.[state.index]) state={index:0,profiles:[fresh()]};
    for(const p of state.profiles){
      if(!p.customName && ['My filter','Мой фильтр'].includes(p.name))p.name=t('Мой фильтр','My filter');
    }
    let cfg,rows,focus='',group='currency',query='',tool='',mode='map',act=1,alt=false,drops=[],original='',revision=0,editingName=false;
    const patchGroups=['unique','currency','card','scarab','affliction','awakened','mtx'];
    const selected=new Set(patchGroups);
    const sharedTiers=new Map();
    const names=['S','A','B','C','D','E+','E-'].map(x=>x+' Tier').concat([1,2,3,4].map(n=>t('Запасы ','Supplies ')+n),[t('Скрытые','Hidden')]);
    const groups={
      currency:t('Валюта','Currency'),unique:t('Уники','Uniques'),card:t('Гадальные карты','Divination cards'),
      vendor:t('Рецепты · 6 гнёзд','Vendor recipes · 6 sockets'),gold:t('Золото','Gold'),league:t('Текущая лига','Current league'),
      scarab:t('Скарабеи и осколки','Scarabs & splinters'),fragment:t('Фрагменты','Fragments'),map:t('Карты, контракты, логбуки','Maps, contracts, logbooks'),
      base:t('Редкие предметы','Rare equipment'),craft:t('Особые базы и крафт','Special bases & crafting'),jewel:t('Самоцветы, фласки, тинктуры','Jewels, flasks, tinctures'),
      campaign:t('Кампания и прокачка','Campaign & leveling'),gem:t('Камни','Gems'),quality:t('Камни с качеством','Quality gems'),
      affliction:t('Лиговые предметы · Affliction','League items · Affliction'),chance:t('Базы для шансинга','Chancing bases'),
      awakened:t('Пробуждённые камни','Awakened gems'),balance:t('Сдвиги тиров','Tier shifts'),mtx:'MTX',default:t('Остальные','Unmatched')
    };
    const categories=groups;
    const tools={preview:t('Предпросмотр выпадения','Drop preview'),check:t('Проверить предмет','Check item'),rules:t('Свои правила','Custom rules')};
    if(typeof bsStorage!=='undefined'){
      const savedGroup=bsStorage.getSubtab(subKey,'filterGroup');
      const savedTool=bsStorage.getSubtab(subKey,'filterTool');
      if(savedGroup&&Object.hasOwn(groups,savedGroup)) group=savedGroup;
      if(savedTool&&Object.hasOwn(tools,savedTool)) tool=savedTool;
    }
    const levels=lang==='ru'?['Мягкий','Обычный','Полустрогий','Строгий','Очень строгий','Убер-строгий','Убер+ строгий']:
      ['Soft','Regular','Semi-strict','Strict','Very strict','Uber strict','Uber+ strict'];
    const limit=()=>[10,9,6,4,2,1,0][cfg.strictness];
    const key=(g,i)=>g+':'+i;
    const visible=(g,i)=>cfg.visibility[key(g,i)]??(g==='default'?cfg.strictness===0:i<=limit());
    const style=(g,i)=>cfg.looks[key(g,i)]??cfg.styles[i]??data.palettes[cfg.theme][i];
    const rank=r=>r.auto===11?11:cfg.overrides[r.id]??cfg.overrides['@'+r.group]??r.auto;
    const profile=()=>state.profiles[state.index];
    const top=el('div','lf-top'),tree=el('div','lf-tree'),inspector=el('aside','lf-inspector');
    const find=input('search','',v=>{query=v.trim().toLowerCase();tool=focus='';center();},{placeholder:t('Поиск правил и предметов','Search rules and items')});
    const dock=el('div','lf-dock');
    const workspace=el('div','lf-grid',el('nav','lf-nav',find,tree,dock),body,inspector);
    root.replaceChildren(top,status,workspace);
    function syncGridHeight(){
      if(!root.isConnected||!workspace.isConnected)return;
      const rect=workspace.getBoundingClientRect();
      if(rect.width<=0&&!workspace.offsetParent)return;
      const pad=document.getElementById('studioHeader')?14:16;
      const h=Math.max(360,Math.floor(window.innerHeight-rect.top-pad));
      root.style.setProperty('--lf-grid-h',h+'px');
    }
    const gridObservers=[];
    if(typeof ResizeObserver!=='undefined'){
      const ro=new ResizeObserver(()=>syncGridHeight());
      ro.observe(top);
      const studioHdr=document.getElementById('studioHeader');
      if(studioHdr)ro.observe(studioHdr);
      gridObservers.push(ro);
    }
    if(signal){
      window.addEventListener('resize',syncGridHeight,{signal});
      signal.addEventListener('abort',()=>gridObservers.forEach(ro=>ro.disconnect()),{once:true});
    }else{
      window.addEventListener('resize',syncGridHeight);
    }
    function save(){
      if(!window.bsStorage.set(storage,JSON.stringify(state)))
        status.textContent=t('Не удалось сохранить в браузере','Browser storage unavailable');
    }
    function load(i,keepTool=false){
      state.index=i;cfg=draft=profile().config;cfg.balance??=data.config.balance;focus=original='';if(!keepTool)tool='';editingName=false;drops=[];render();
    }
    function modal(...kids){
      const dialog=el('dialog','',row(button(t('Закрыть','Close'),()=>dialog.close())),...kids);
      dialog.addEventListener('catalogchange',()=>{
        const patch=dialog.querySelector('textarea');
        call(patch?'patch':'generate',patch?{groups:[...selected]}:{},d=>{
          dialog.querySelector('pre').textContent=patch?d.block:d.text;
        });
      });
      dialog.onclose=()=>dialog.remove();root.append(dialog);dialog.showModal();return dialog;
    }
    function toolbar(){
      const list=state.profiles;
      const choose=indexed(list.map(x=>x.name),state.index,load);
      const renameBtn=button('✎',()=>{
        editingName=!editingName;toolbar();
        if(editingName){const inp=top.querySelector('.lf-rename-input');inp?.focus();inp?.select();}
      },'lf-rename-btn'+(editingName?' lf-active':''));
      renameBtn.dataset.lfRename='1';
      renameBtn.title=renameBtn.ariaLabel=t('Переименовать профиль','Rename profile');
      let nameInput=null;
      if(editingName){
        nameInput=input('text',profile().name,v=>{profile().name=v;profile().customName=true;choose.selectedOptions[0].text=v;save();},{maxLength:64,placeholder:t('Имя фильтра','Filter name')});
        nameInput.className='lf-rename-input';
        nameInput.onkeydown=e=>{if(e.key==='Enter'||e.key==='Escape'){e.preventDefault();editingName=false;toolbar();}};
      }
      const add=p=>{list.push(p);load(list.length-1);};
      const newBtn=button(t('Новый','New'),()=>add(fresh()));newBtn.dataset.lfNew='1';
      const dupBtn=button(t('Дублировать','Duplicate'),()=>add({...structuredClone(profile()),name:profile().name+' (2)'}));dupBtn.dataset.lfDup='1';
      const delBtn=button(t('Удалить','Delete'),async ()=>{
        if(!(await bsConfirm(t('Удалить профиль?','Delete profile?'))))return;
        list.splice(state.index,1);if(!list.length)list.push(fresh());load(0);
      });delBtn.dataset.lfDel='1';
      const actions=row(choose,renameBtn,nameInput,newBtn,dupBtn,delBtn,button(t('Импорт фильтра','Import filter'),patch,'lf-import'),
        indexed(data.themes,cfg.theme,v=>{cfg.theme=v;render();}),
        button(t('Показать код','View code'),()=>call('generate',{},d=>modal(el('pre','',d.text))),'lf-code'),
        button(t('Скачать .filter','Download .filter'),()=>call('generate',{},d=>download(d.text,(profile().name.trim()||t('Мой фильтр','My filter'))+'.filter')),'lf-primary'));
      const toggle=input('checkbox',cfg.balance,v=>{cfg.balance=v;focus='';drops=[];render();});
      toggle.className='bs-toggle lf-weights';
      const counter=el('b','lf-count',String(cfg.balance?data.shiftCount:0));
      const hint=[t('Включая прочее','Includes unmatched'),t('Без свитков мудрости','No wisdom scrolls'),t('До E−','Through E−'),t('До D','Through D'),t('До B','Through B'),t('До A','Through A'),t('S · валюта от 2','S · currency 2+')];
      top.replaceChildren(actions,row(el('div','lf-levels',...levels.map((x,i)=>button(x,()=>{cfg.strictness=i;render();},cfg.strictness===i?'lf-active':''))),
        note(hint[cfg.strictness]),label(t('Только временные лучи','Temporary beams only'),input('checkbox',cfg.temporary,v=>{cfg.temporary=v;render();})),
        label(t('Учитывать изменённые веса дропа','Reflect custom drop weights'),toggle)),
        row(note(t('Настройки фильтра хранятся в этом браузере. Сервер не изменится.','Filter profiles are stored in this browser. The server is not changed.')),
          note(t('Только уники, валюта, гадальные карты и скарабеи.','Only uniques, currency, divination cards and scarabs.')),
          button(t('Сдвиги тиров','Tier shifts'),()=>navigate('balance'),'lf-shifts'),counter));
    }
    function navigate(g,view=''){
      query=find.value=focus='';group=g;tool=view;body.scrollTop=0;
      if(typeof bsStorage!=='undefined'){
        bsStorage.setSubtab(subKey,'filterGroup',Object.hasOwn(groups,g)?g:'currency');
        bsStorage.setSubtab(subKey,'filterTool',view&&Object.hasOwn(tools,view)?view:'');
      }
      render();
    }
    function render(refresh=false){
      if(!refresh)save();
      toolbar();
      rows=[...(cfg.balance?data.rows:data.stock)];
      sharedTiers.clear();
      for(const r of rows)if(r.unique){
        const pool=sharedTiers.get(r.base);
        if(pool){pool.count++;pool.tier=Math.min(pool.tier,rank(r));}
        else sharedTiers.set(r.base,{count:1,tier:rank(r)});
      }
      for(const [g,list] of Object.entries(cfg.extraBases))for(const base of list){
        if(g==='unique'&&sharedTiers.has(base))continue;
        rows.push({id:'extra:'+g+':'+base,group:g,name:base,base,auto:4,unique:g==='unique'});
      }
      tree.replaceChildren();dock.replaceChildren();
      const headings={currency:t('Валюта и награды','Currency & rewards'),scarab:t('Эндгейм (68+)','Endgame (68+)'),campaign:t('Кампания (1–67)','Campaign (1–67)'),affliction:t('Разное','Miscellaneous')};
      for(const [g,name] of Object.entries(groups)){
        if(headings[g])tree.append(el('h4','',headings[g]));
        tree.append(button(name,()=>navigate(g),!tool&&group===g?'lf-active':''));
      }
      for(const [id,title] of Object.entries(tools))dock.append(button(title,()=>navigate(group,id),'lf-'+id+(tool===id?' lf-active':'')));
      center();
      requestAnimationFrame(syncGridHeight);
    }
    function center(){
      revision++;body.replaceChildren();
      if(tool){inspect();return ({rules,preview,check})[tool]();}
      const matches=x=>x.toLowerCase().includes(query);
      const buckets=new Map();
      for(const r of rows){
        if(query?!matches([r.name,r.base,groups[r.group],names[rank(r)]].join(' ')):group==='balance'?!r.tierShifted:r.group!==group)continue;
        if(!buckets.has(r.group))buckets.set(r.group,names.map(()=>[]));
        buckets.get(r.group)[rank(r)].push(r);
      }
      if(!query&&!buckets.size&&!['balance','mtx'].includes(group))buckets.set(group,names.map(()=>[]));
      if(query)cfg.rules.forEach((r,i)=>{if(matches(r.name+' '+r.conditions.map(c=>c.value).join(' ')))body.append(button(r.name,()=>openCustom(i)));});
      const entries=[];
      for(const [g,tiers] of buckets){
        const all='@'+g;
        body.append(row(el('h3','',groups[g]||g),g==='default'?null:indexed([t('Вся группа · авто','Group · auto'),...names],(cfg.overrides[all]??-1)+1,v=>{
          if(v)cfg.overrides[all]=v-1;else delete cfg.overrides[all];render();
        })));
        if(g==='mtx'){
          body.append(note(t('Выдаётся на аккаунт без предмета на земле','Account unlocks without ground items')));
          tiers.flat().forEach(r=>body.append(row(r.name,indexed(names,rank(r),v=>{cfg.overrides[r.id]=v;render();}))));
          continue;
        }
        if(g==='unique')body.append(note(t('Для общей базы применяется лучший тир','Shared bases use the best tier')));
        tiers.forEach((list,i)=>{
          if(!list.length&&(g==='default'?i!==4:query||group==='balance'||g!=='currency'&&i>6))return;
          const id=key(g,i),pick=()=>{focus=id;inspector.scrollTop=0;center();},show=visible(g,i);
          const shifted=list.find(r=>r.tierShifted);
          const isEmpty=list.length===0;
          const lockedHidden=list.length>0&&list.every(r=>r.auto===11);
          const visActionBtn=lockedHidden?null:button(show?t('Скрыть','Hide'):t('Показать','Show'),ev=>{ev.stopPropagation();cfg.visibility[id]=!show;save();center();},show?'lf-on':'lf-off');
          if(visActionBtn){
            visActionBtn.dataset.visState=String(show);
            visActionBtn.dataset.visAction=show?'hide':'show';
            visActionBtn.title=show?t('Сейчас: виден в фильтре — нажмите, чтобы скрыть','Currently visible — click to hide'):t('Сейчас: скрыт фильтром — нажмите, чтобы показать','Currently hidden — click to show');
          }
          const line=el('div','lf-entry'+(focus===id?' lf-selected':'')+(isEmpty?' lf-entry-empty':''),
            plate(isEmpty?t('Пустой тир','Empty tier'):(shifted||list[0])?.base||'—',style(g,i),pick,!show,isEmpty?'lf-empty-plate':''),
            el('strong','',g==='default'?groups.default:names[i],badge(shifted)),note(String(list.length)),
            lockedHidden?note(t('Скрыто','Hidden')):visActionBtn);
          line.onclick=pick;body.append(line);entries.push({id,line});
        });
      }
      if(entries.length){
        if(!focus||!entries.some(e=>e.id===focus)){
          focus=entries[0].id;
          entries[0].line.classList.add('lf-selected');
        }
      }else if(!focus.startsWith('custom:')){
        focus='';
      }
      inspect();
      if(!body.childElementCount)body.append(note(t('Нет совпадений','No matches')));
    }
    function inspect(){
      inspector.replaceChildren(note(t('Выберите правило, чтобы изменить вид, звук и состав предметов','Select a rule to edit appearance, sound and items')));
      if(!focus)return;
      const [g,n]=focus.split(':');
      const rule=g==='custom'?cfg.rules[Number(n)]:null;
      const tier=rule?.tier??Number(n);
      const list=rows.filter(r=>r.group===g&&rank(r)===tier&&(query||group!=='balance'||r.tierShifted));
      const matched=r=>(r.name+' '+r.base).toLowerCase().includes(query);
      list.sort((a,b)=>Number(!!b.tierShifted)-Number(!!a.tierShifted));
      if(query)list.sort((a,b)=>Number(matched(b))-Number(matched(a)));
      const sample=rule?.conditions.find(c=>c.field==='BaseType')?.value||rule?.name||list[0]?.base||groups[g];
      const s=structuredClone(rule?.style??style(g,tier)),preview=el('div','lf-ground');
      function update(){
        if(rule)rule.style=s;else cfg.looks[focus]=s;
        save();show();
        const p=body.querySelector('.lf-selected .lf-drop');
        if(p){const isEmpty=p.classList.contains('lf-empty-plate');p.replaceWith(plate(isEmpty?t('Пустой тир','Empty tier'):sample,s,()=>{},false,isEmpty?'lf-empty-plate':''));}
      }
      function show(){preview.replaceChildren(plate(sample,s,()=>{}));}
      show();
      const colors=['',...data.colors],colorNames=[t('Выкл','Off'),...lang==='ru'?
        ['Красный','Зелёный','Синий','Коричневый','Белый','Жёлтый','Голубой','Серый','Оранжевый','Розовый','Фиолетовый']:data.colors];
      const shapeNames=lang==='ru'?['Круг','Ромб','Шестиугольник','Квадрат','Звезда','Треугольник','Крест','Луна','Капля','Змей','Пятиугольник','Домик']:data.shapes;
      const sizeNames=lang==='ru'?['Крупная','Средняя','Малая']:['Large','Medium','Small'];
      const picker=(k,name)=>label(name,row(input('color','#'+s[k].slice(0,3).map(x=>x.toString(16).padStart(2,'0')).join(''),v=>{
        s[k]=[...v.slice(1).match(/../g).map(x=>parseInt(x,16)),s[k][3]];update();
      }),input('range',s[k][3],v=>{s[k][3]=v;update();},{min:0,max:255,title:'Alpha'})));
      const lockedInspectorHidden=!rule&&list.length>0&&list.every(r=>r.auto===11);
      const curShow=rule?!!rule.show:visible(g,tier);
      const inspectorVisNode=lockedInspectorHidden?note(t('Скрыто','Hidden')):rule?select([true,false],curShow,v=>{rule.show=v;save();center();},[t('Виден','Shown'),t('Скрыт','Hidden')]):(()=>{
        const b=el('span','lf-vis-badge '+(curShow?'is-shown':'is-hidden'),curShow?t('Виден','Shown'):t('Скрыт','Hidden'));
        b.dataset.inspectorVis=String(curShow);
        return b;
      })();
      inspector.replaceChildren(el('h3','',(rule?.name||groups[g])+' · '+names[tier]),preview,
        row(inspectorVisNode,
        button(t('Стиль темы','Theme style'),()=>{if(rule)delete rule.style;else delete cfg.looks[focus];render();})),

        row(picker('text',t('Текст','Text')),picker('border',t('Рамка','Border')),picker('background',t('Фон','Background')),
          label(t('Шрифт','Font'),input('range',s.font,v=>{s.font=v;update();},{min:18,max:45}))),
        row(label(t('Луч','Beam'),select(colors,s.beam,v=>{s.beam=v;update();},colorNames)),label(t('Временный','Temp'),input('checkbox',s.temp,v=>{s.temp=v;update();}))),
        el('div','lf-icon-grid',
          label(t('Иконка','Icon'),select(colors,s.icon,v=>{s.icon=v;update();},colorNames)),
          label(t('Форма','Shape'),select(data.shapes,s.shape,v=>{s.shape=v;update();},shapeNames)),
          label(t('Размер','Size'),select([0,1,2],s.size,v=>{s.size=v;update();},sizeNames))),
        row(label(t('Звук','Sound'),indexed([colorNames[0],...Array.from({length:16},(_,i)=>i+1)],s.sound,v=>{s.sound=v;update();})),
          label(t('Громкость','Volume'),input('range',s.volume,v=>{s.volume=v;update();},{min:0,max:300})),
          input('text',s.custom,v=>{s.custom=v;update();},{placeholder:'CustomAlertSound.wav'}),
          button(t('▶ Пример сигнала','▶ Sample beep'),()=>{
            if(!s.sound||s.custom)return;
            const ctx=new AudioContext(),osc=ctx.createOscillator(),gain=ctx.createGain();
            osc.frequency.value=320+65*s.sound;gain.gain.value=s.volume/2000;
            gain.gain.exponentialRampToValueAtTime(.0001,ctx.currentTime+.23);
            osc.connect(gain).connect(ctx.destination);osc.onended=()=>ctx.close();osc.start();osc.stop(ctx.currentTime+.25);
          })));
      if(rule)return;
      const members=el('div','lf-members');
      let count=60;
      function memberLabel(r){
        const pool=r.unique&&sharedTiers.get(r.base);
        const shared=pool?.count>1&&r.tierShifted
          ?note(t('Общая база','Shared base')+' · '+tierName(pool.tier)):null;
        return el('span','',r.name,badge(r),note((r.unique?r.base+' · ':'')+(r.weight??'—')),shared);
      }
      function showMembers(term=''){
        members.replaceChildren();
        const subset=list.filter(r=>(r.name+' '+r.base).toLowerCase().includes(term.toLowerCase()));
        if(!subset.length){
          members.append(note(list.length===0?t('В этом тире сейчас нет предметов','No items in this tier'):t('Нет совпадений','No matches')));
          return;
        }
        subset.slice(0,count).forEach(r=>members.append(row(memberLabel(r),
          r.auto===11?null:select([...names.keys(),-1],tier,v=>{
            if(v===-1)delete cfg.overrides[r.id];else cfg.overrides[r.id]=v;
            focus=key(g,rank(r));render();
          },[...names,t('Авто','Auto')]),
          r.id.startsWith('extra:')?button('×',()=>{cfg.extraBases[g]=cfg.extraBases[g].filter(x=>x!==r.base);delete cfg.overrides[r.id];render();}):null)));
        if(subset.length>count)members.append(button(t('Ещё','More'),()=>{count+=60;showMembers(term);}));
      }
      showMembers();
      const custom=input('text','',()=>{},{placeholder:t('Тип базы','Base type'),maxLength:300});
      if(g!=='default')inspector.append(row(custom,button('+',()=>{
        const name=custom.value.trim();if(!name)return;
        const existing=rows.filter(r=>r.group===g&&r.base===name);
        if(existing.length)existing.forEach(r=>cfg.overrides[r.id]=tier);
        else{(cfg.extraBases[g]??=[]).push(name);cfg.overrides['extra:'+g+':'+name]=tier;}
        render();
      })),input('search','',v=>showMembers(v),{placeholder:t('Предметы тира','Tier items')}),members);
      inspector.insertBefore(button(t('Сбросить правило к стандарту','Reset rule to default'),()=>{
        delete cfg.looks[focus];delete cfg.visibility[focus];
        for(const r of rows)if(r.group===g&&(rank(r)===tier||r.auto===tier)){
          delete cfg.overrides[r.id];
          if(r.id.startsWith('extra:'))cfg.extraBases[g]=cfg.extraBases[g].filter(x=>x!==r.base);
        }
        render();
      },'lf-reset'),inspector.querySelector('.lf-members'));
    }
    function openCustom(i){
      navigate(group,'rules');focus='custom:'+i;inspect();body.querySelectorAll('.lf-card')[i]?.scrollIntoView({block:'nearest'});
    }
    function jump(x){
      if(x.reason==='custom')return openCustom(cfg.rules.findIndex(r=>r.name===x.name));
      focus=x.reason==='default'?'default:4':x.name;
      group=focus.split(':')[0];tool='';render();
      body.querySelector('.lf-selected')?.scrollIntoView({block:'nearest'});
    }
    function drop(baseType,areaLevel=83,rarity='Normal'){
      const r=rows.find(x=>x.base===baseType&&!x.unique);
      const cls={currency:'Stackable Currency',scarab:'Map Fragments',card:'Divination Cards',map:'Maps',gem:'Active Skill Gems'};
      const itemClass=r?.itemClass||'';
      const equipment={'Body Armour':'Body Armours',Staff:'Staves',Warstaff:'Warstaves',Boots:'Boots',Gloves:'Gloves'};
      return {baseType,class:cls[r?.group]||equipment[itemClass]||(itemClass?itemClass+'s':''),rarity,itemLevel:areaLevel,areaLevel,dropLevel:r?.level||1,
        sockets:0,linkedSockets:0,quality:0,corrupted:false,fracturedItem:false,synthesisedItem:false,stackSize:1,mapTier:r?.group==='map'?16:0};
    }
    function check(){
      const area=el('textarea',''),result=card(),options=el('datalist','');
      options.id='lf-items';
      const choices=rows.filter(x=>!['mtx','campaign','vendor','chance','quality'].includes(x.group));
      for(const name of new Set(choices.map(x=>x.name)))options.append(new Option(name,name));
      const lookup=input('search','',v=>{area.value=v;test();},{placeholder:t('Поиск по базе','Catalog lookup')});
      lookup.setAttribute('list',options.id);
      area.placeholder=t('Вставьте текст предмета из игры (Ctrl+C)','Paste item text from game (Ctrl+C)');
      let timer;
      if(signal)signal.onabort=()=>clearTimeout(timer);
      function test(){
        clearTimeout(timer);
        const seq=++revision;
        timer=setTimeout(()=>{
          if(!area.isConnected || signal?.aborted)return;
          const text=area.value.trim(),lines=text.split(/\r?\n/);
          if(seq!==revision||!text)return result.replaceChildren();
          const field=re=>lines.find(x=>re.test(x))?.split(':').slice(1).join(':').trim()||'';
          const separator=lines.findIndex(x=>x.startsWith('----'));
          const header=lines.slice(0,separator<0?lines.length:separator);
          const base=header.at(-1)||text,known=choices.find(r=>r.unique&&r.name===header.at(-2))||choices.find(r=>r.name===base)||
            choices.filter(r=>!r.unique&&base.includes(r.base)).sort((a,b)=>b.base.length-a.base.length)[0];
          const rarity=field(/^(Rarity|Редкость):/);
          const d=drop(known?.base||base,83,known?.unique?'Unique':({Обычный:'Normal',Волшебный:'Magic',Редкий:'Rare',Уникальный:'Unique'})[rarity]||(['Unique','Rare','Magic','Normal'].includes(rarity)?rarity:known?.group==='base'&&!rarity?'Rare':'Normal'));
          d.class=field(/^(Item Class|Класс предмета|Класс):/)||d.class;
          const number=re=>Number(field(re).match(/\d+/)?.[0]||0);
          d.itemLevel=number(/^(Item Level|Уровень предмета):/)||d.itemLevel;
          d.quality=number(/^(Quality|Качество):/);d.stackSize=number(/^(Stack Size|Размер стопки):/)||1;
          d.mapTier=number(/^(Map Tier|Уровень карты):/)||d.mapTier;
          const sockets=field(/^(Sockets|Гнёзда|Гнезда):/).split(' ').map(x=>x.replaceAll('-','').length);
          d.sockets=sockets.reduce((a,b)=>a+b,0);d.linkedSockets=Math.max(...sockets);
          d.corrupted=/Corrupted|Осквернен/i.test(text);d.fracturedItem=/Fractured Item|Расколотый предмет/i.test(text);d.synthesisedItem=/Synthesised Item|Синтезированный предмет/i.test(text);
          call('evaluate',{items:[d]},({items:[x]})=>{
            if(seq!==revision)return;
            result.replaceChildren(row(x.show?t('Показать','Show'):t('Скрыть','Hide'),x.reason==='custom'?x.name:(groups[x.name.split(':')[0]]||groups.default)+' · '+names[x.tier],badge(x)),
              el('div','lf-ground',plate(d.baseType,x.style,()=>jump(x))));
          });
        },120);
      }
      area.oninput=test;body.append(el('h3','',tools.check),lookup,options,area,result);
    }
    function scenario(){
      // Choose the scenario mix first, then use published weights within each pool.
      function pick(pool){
        const weight=r=>r.weight??1;
        let roll=Math.random()*pool.reduce((sum,r)=>sum+weight(r),0);
        return pool.find(r=>(roll-=weight(r))<0)??pool[0];
      }
      if(mode==='all'){
        const samples=names.map((_,i)=>rows.find(r=>rank(r)===i&&r.group==='currency')||rows.find(r=>rank(r)===i&&!['vendor','mtx','chance'].includes(r.group)));
        return samples.filter(Boolean).map(r=>({...drop(r.base,r.group==='campaign'?35:83,r.unique?'Unique':r.group==='base'?'Rare':'Normal'),quality:r.quality||0})).concat(drop('Driftwood Club'));
      }
      const boss=mode==='boss',campaign=mode==='campaign',level=campaign?[5,15,25,35,42,48,53,58,62,67][act-1]:83;
      const bases=rows.filter(r=>r.group==='base'&&r.level<=level&&r.weight>0&&rank(r)>=2);
      const scarabs=rows.filter(r=>r.group==='scarab'&&r.base.includes('Scarab')&&r.level<=level&&rank(r)>=2&&r.weight>0);
      const minor=['Scroll of Wisdom','Portal Scroll','Orb of Transmutation','Orb of Augmentation','Chromatic Orb','Orb of Alteration','Armourer\'s Scrap','Blacksmith\'s Whetstone'];
      const pool=rows.filter(r=>minor.includes(r.base)&&r.level<=level&&r.group==='currency'&&rank(r)>=2&&r.weight!==0);
      const out=[];
      for(let i=0;i<(boss?22:campaign?12:24);i++){
        const roll=Math.random();
        if(roll<.32)out.push(drop(pick(bases)?.base||'Iron Ring',level,'Rare'));
        else if(!campaign&&roll<.41)out.push(drop(pick(scarabs)?.base||'Chaos Orb',level));
        else if(level>=12&&roll<(campaign ? .34 : boss ? .73 : .49))out.push(drop('Chaos Orb',level));
        else out.push(drop(pool.length?pick(pool).base:'Scroll of Wisdom',level));
      }
      if(!campaign&&Math.random()<(boss ? .8 : .025)){
        const tier=Math.random()<(boss ? .25 : .03)?0:1;
        const premium=rows.filter(r=>r.group==='currency'&&rank(r)===tier&&r.base!=='Mirror of Kalandra'&&r.weight>0);
        const mirror=Math.random()<(boss ? .01 : .00001);
        out.push(drop(mirror?'Mirror of Kalandra':pick(premium)?.base||'Divine Orb'));
      }
      return out;
    }
    function preview(){
      const ground=el('div','lf-ground'),summary=note('');
      function paint(items){
        ground.replaceChildren();summary.textContent=items.filter(x=>x.show).length+' / '+items.length;
        for(const x of items)if(x.show||alt){
          const label=plate((x.drop.stackSize>1?x.drop.stackSize+' × ':'')+x.drop.baseType,x.style,()=>jump(x),!x.show);
          if(x.tierShifted)label.append(badge(x));
          ground.append(label);
        }
      }
      function run(again){
        const seq=++revision;
        if(again||!drops.length)drops=mode.startsWith('T')?[]:scenario();
        const done=({items})=>{if(seq===revision){drops=items.map(x=>x.drop);paint(items);}};
        if(drops.length)call('evaluate',{items:drops},done);
        else call('simulate',{tier:Number(mode.slice(1)),mode:'map'},done);
      }
      const maps=Array.from({length:17},(_,i)=>'T'+(i+1));
      body.append(row(select(['map','boss','all','campaign',...maps],mode,v=>{mode=v;drops=[];center();},
        [t('Обычная карта T16','Normal T16 map'),t('Богатый дроп / Босс','Rich loot / Boss'),t('Витрина всех тиров','All tiers'),t('Кампания','Campaign'),...maps.map(x=>x+t(' · сервер',' · server'))]),
        mode==='campaign'?select([1,2,3,4,5,6,7,8,9,10],act,v=>{act=v;run(true);}):null,
        button(t('Симулировать','Roll drops'),()=>run(true),'lf-primary'),summary,
        label(t('Показать скрытые (Alt)','Show hidden (Alt)'),input('checkbox',alt,v=>{alt=v;run(false);}))),ground);
      run(false);
    }
    function rules(){
      const fresh=()=>({field:'BaseType',op:'==',value:'Chaos Orb'});
      const list=cfg.rules;
      body.append(row(t('Первое совпадение имеет приоритет','First match wins'),button(t('+ Правило','+ Rule'),()=>{
        list.push({name:t('Правило ','Rule ')+(list.length+1),enabled:true,show:true,tier:2,conditions:[fresh()]});render();
      })));
      list.forEach((r,i)=>{
        const move=j=>{focus='';if(j>=0&&j<list.length){list.splice(i,1);list.splice(j,0,r);render();}};
        const block=card(row(input('checkbox',r.enabled,v=>r.enabled=v),input('text',r.name,v=>r.name=v),
          button(t('Вид','Style'),()=>openCustom(i)),select([true,false],r.show,v=>{r.show=v;inspect();},[t('Показать','Show'),t('Скрыть','Hide')]),indexed(names,r.tier,v=>{r.tier=v;inspect();}),
          button('↑',()=>move(i-1)),button('↓',()=>move(i+1)),button(t('Удалить','Delete'),()=>{focus='';list.splice(i,1);render();})));
        r.conditions.forEach((c,j)=>{
          const bool=['Corrupted','FracturedItem','SynthesisedItem'].includes(c.field);
          const str=['Class','BaseType'].includes(c.field);
          const opts=bool?['True','False']:c.field==='Rarity'?['Normal','Magic','Rare','Unique']:null;
          block.append(row(select(data.fields,c.field,v=>{
            c.field=v;c.op='==';c.value=v==='Rarity'?'Normal':['Corrupted','FracturedItem','SynthesisedItem'].includes(v)?'True':v==='Class'?'Rings':v==='BaseType'?'Chaos Orb':'1';render();
          },data.fields.map(key=>key==='BaseType'?t('Тип базы','Base type'):key)),select(bool||str?['==']:['==','>=','<='],c.op,v=>c.op=v),
          opts?select(opts,c.value,v=>c.value=v):input(str?'text':'number',c.value,v=>c.value=String(v)),
          r.conditions.length>1?button('×',()=>{r.conditions.splice(j,1);render();}):null));
        });
        block.append(button(t('+ Условие','+ Condition'),()=>{r.conditions.push(fresh());render();}));
        body.append(block);
      });
    }
    function patch(){
      const area=el('textarea',''),preview=el('pre','');
      area.placeholder='NeverSink · .filter';area.value=original;area.oninput=()=>original=area.value;
      const file=input('file','',()=>{},{accept:'.filter'});
      file.onchange=async()=>{if(file.files.length)area.value=original=await file.files[0].text();};
      const run=save=>call('patch',{input:save?original:'',groups:[...selected]},d=>{
        preview.textContent=d.block;
        if(save&&d.text)download(d.text,'LocalExile_Patched.filter');
        else if(save)root.querySelector('dialog output').textContent=t('Вставьте фильтр','Paste a filter');
      });
      modal(card(el('output',''),file,area,row(...patchGroups.map(k=>label(categories[k],input('checkbox',selected.has(k),v=>{
        if(v)selected.add(k);else selected.delete(k);run(false);
      })))),row(button(t('Скачать с правками','Download patched filter'),()=>run(true),'lf-primary'),t('Приоритетный блок','Priority block')),preview));
      run(false);
    }
    root.addEventListener('input',save);
    root.addEventListener('change',save);
    load(state.index,true);
    let busy=false;
    async function refreshCatalog(){
      if(signal?.aborted||!root.isConnected){clearInterval(timer);return;}
      if(busy||document.hidden)return;
      busy=true;
      try {
        const version=await request('/api/filter/version');
        if(!version.ok||version.data.version===data.version||signal?.aborted)return;
        const next=await request('/api/filter/catalog');
        if(!next.ok||!root.isConnected||signal?.aborted)return;
        const item=tool==='check'?body.querySelector('textarea')?.value:'';
        setCatalog(next.data);
        drops=[];
        render(true);
        root.querySelector('dialog[open]')?.dispatchEvent(new Event('catalogchange'));
        if(item){
          const area=body.querySelector('textarea');
          area.value=item;
          area.dispatchEvent(new Event('input'));
        }
      } finally {busy=false;}
    }
    const timer=setInterval(refreshCatalog,1000);
    document.addEventListener('bs-profile-applied',refreshCatalog,{signal});
    signal?.addEventListener('abort',()=>clearInterval(timer),{once:true});
    document.addEventListener('visibilitychange',refreshCatalog,{signal});
  });
};
let held=false;
function altToggle(e){
  if(e.key!=='Alt')return;
  const box=document.querySelector('.lf-body input[type=checkbox]');
  if(!box?.getClientRects().length){held=false;return;}
  if(e.type==='keydown'&&!e.repeat&&box&&!box.checked&&document.querySelector('.lf-preview.lf-active')){
    e.preventDefault();held=true;box.click();
  }else if(e.type==='keyup'&&held){held=false;if(box?.checked&&document.querySelector('.lf-preview.lf-active'))box.click();}
}
document.addEventListener('keydown',altToggle);
document.addEventListener('keyup',altToggle);
})();
