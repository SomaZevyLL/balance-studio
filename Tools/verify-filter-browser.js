async function main(){
 const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
 const wait=ms=>new Promise(r=>setTimeout(r,ms));
 const screens=new Map();
 const profile=path.resolve('chrome-filter-'+(process.argv[3]||'main'));
 try{fs.rmSync(profile,{recursive:true,force:true});}catch{}
 const chrome=require('node:child_process').spawn(path.join(process.env.ProgramFiles,'Google','Chrome','Application','chrome.exe'),
   ['--headless=new','--no-first-run','--no-default-browser-check','--disable-background-networking','--disable-sync','--disable-extensions','--disable-gpu','--remote-debugging-port=0','--user-data-dir='+profile,'about:blank'],{windowsHide:true,stdio:'ignore'});
 let send;
 try{
   const portFile=path.join(profile,'DevToolsActivePort');
   for(let i=0;i<100&&!fs.existsSync(portFile);i++)await wait(100);
   const port=fs.readFileSync(portFile,'utf8').split('\n')[0].trim();
   const targets=await (await fetch('http://127.0.0.1:'+port+'/json/list')).json();
   const ws=new WebSocket(targets.find(t=>t.type==='page').webSocketDebuggerUrl);
   await new Promise(resolve=>ws.onopen=resolve);
   const pending=new Map(),errors=[],downloads=[],canceled=new Set();
   let seq=0;
   ws.onmessage=e=>{
     const {id,method,params:p,result,error}=JSON.parse(e.data);
     if(id){pending.get(id)?.(result,error);pending.delete(id);return;}
     if(method==='Network.loadingFailed' && p.canceled) canceled.add(p.requestId);
     if(method==='Network.loadingFailed'&&!p.canceled)errors.push(p.errorText);
     if(method==='Runtime.exceptionThrown')errors.push(p.exceptionDetails.exception?.description||p.exceptionDetails.text);
     if(method==='Runtime.consoleAPICalled'&&p.type==='error')errors.push(p.args[0]?.value);
     if(method==='Network.responseReceived'&&p.response.status>=400)errors.push(p.response.status+' '+p.response.url);
     if(method==='Network.requestWillBeSent'&&/^https?:/.test(p.request.url)&&new URL(p.request.url).hostname!=='localhost')errors.push('external '+p.request.url);
     if(method==='Page.downloadWillBegin')downloads.push(p.suggestedFilename);
   };
   send=(method,params={})=>new Promise((resolve,reject)=>{
     pending.set(++seq,(value,error)=>error?reject(Error(error.message)):resolve(value));
     ws.send(JSON.stringify({id:seq,method,params}));
   });
   for(const domain of ['Page','Runtime','Network'])await send(domain+'.enable');
   await send('Page.setDownloadBehavior',{behavior:'allow',downloadPath:process.cwd()});
   const toolsMode=process.argv[3]==='tools';
   if(toolsMode){
     // Keep the production origins in Chrome, but never send traffic to the running server.
     const onMessage=ws.onmessage;
     ws.onmessage=async event=>{
       const {method,params:p}=JSON.parse(event.data);
       if(method!=='Fetch.requestPaused')return onMessage(event);
       const url=new URL(p.request.url);
       try{
         assert.equal(url.hostname,'localhost');
         assert(['7075','7076'].includes(url.port));
         url.port=String(Number(process.argv[2])+Number(url.port)-7075);
         const res=await fetch(url,{method:p.request.method,headers:{'Content-Type':'application/json'},body:p.request.postData});
         const body=Buffer.from(await res.arrayBuffer()).toString('base64');
         await send('Fetch.fulfillRequest',{requestId:p.requestId,responseCode:res.status,body,
           responseHeaders:[{name:'Content-Type',value:res.headers.get('content-type')||'text/plain'}]});
       }catch(e){
         // Chrome invalidates an interception when the page cancels the original request.
         if(e.message==='Invalid InterceptionId.' && canceled.has(p.networkId))return;
         errors.push(url.pathname+' '+String(e));
         await send('Fetch.failRequest',{requestId:p.requestId,errorReason:'Failed'}).catch(()=>{});
       }
     };
     await send('Fetch.enable',{patterns:[{urlPattern:'http*'}]});
   }
   const js=async expression=>{
     const r=await send('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true});
     if(r.exceptionDetails)throw Error(r.exceptionDetails.exception.description);
     return r.result.value;
   };
   const until=async expression=>{
     for(let i=0;i<(toolsMode?70:200);i++){if(await js(expression))return;await wait(100);}
     throw Error(expression+' '+await js(`document.querySelector('.ib output')?.innerText || document.querySelector('.lm-chart')?.innerText || document.querySelector('.lf output')?.title || document.querySelector('.lf')?.innerText.slice(0,390) || document.body.innerText.slice(0,160)`));
   };
   const click=selector=>js(`(()=>{const n=document.querySelector(${JSON.stringify(selector)});if(typeof n.click==='function')n.click();else n.dispatchEvent(new MouseEvent('click',{bubbles:true}));})()`);
   // P6.2d renders secondary links only while the More directory is open.
   async function guestDirectory(){
     await click('#pTabs [data-ptab="more"]');
     await until("document.querySelector('#pTabs')?.dataset.active==='more' && document.querySelectorAll('.pl-directory [data-ptab]').length===9");
     assert.equal(await js("document.querySelectorAll('#pTabs [data-ptab]').length"),7);
     const ids=await js("Array.from(document.querySelectorAll('#pTabs [data-ptab],.pl-directory [data-ptab]'),n=>n.dataset.ptab)");
     for(const id of ['patchnotes','core','challenges','cosmetics','filter','labyrinth','trees','dropfeed','deaths'])
       assert(ids.includes(id),'Missing portal destination '+id);
   }
   async function openGuest(id){
     await guestDirectory();
     await click('.pl-directory [data-ptab="'+id+'"]');
     await until("document.querySelector('#pTabs')?.dataset.active==="+JSON.stringify(id));
   }
   async function checkStrictExport(){
     const result=await js(`(async()=>{
       const config={strictness:6,theme:0};
       const post=async(op,body)=>(await fetch('/api/filter/'+op,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({config,...body})})).json();
       const {text}=await post('generate',{});
       const items=[['Scroll of Wisdom','Stackable Currency',40,0],['Gold','Gold',499,0],['Gold','Gold',500,0],['Map (Tier 1)','Maps',1,17]]
         .map(([baseType,cls,stackSize,mapTier])=>({baseType,class:cls,stackSize,mapTier,areaLevel:83,rarity:'Normal'}));
       const evaluated=await post('evaluate',{items});
       return {show:evaluated.items.map(x=>x.show),t17:text.includes('MapTier >= 17'),
         sounds:text.includes('PlayAlertSound 6 300')&&!text.includes('CustomAlertSound '),external:/https?:|[a-z]:[\\\\/]/i.test(text)};
     })()`);
     assert.deepEqual(result,{show:[false,false,true,true],t17:true,sounds:true,external:false});
   }
   async function checkWeights(lang,base){
     await checkStrictExport();
     if(base===7075)return;
     assert.equal(await js("document.querySelector('.lf-shift').textContent"),'T2 → T0');
     await js("fetch('/fixture/weights?mode=off').then(r=>r.ok)");
     await until("document.querySelector('.lf-shift')?.textContent==='T2 → "+(lang==='ru'?'Выкл':'Off')+"'");
     await js("fetch('/fixture/weights?mode=default').then(r=>r.ok)");
     await until("document.querySelector('.lf-shift')?.textContent==='T2 → T0'");
   }
   try{
     for(const base of [Number(process.argv[2]),...process.argv[3]!=='tools'&&process.env.BS_FILTER_LIVE==='1'?[7075]:[]])
     for(const guest of [false,true])for(const width of [1366,1920])for(const lang of ['ru','en']){
       const site=(toolsMode?7075:base)+Number(guest);
       await send('Emulation.setDeviceMetricsOverride',{width,height:width===1366?768:1080,deviceScaleFactor:1,mobile:false});
       const {identifier}=await send('Page.addScriptToEvaluateOnNewDocument',{source:`if(window===top && location.hostname==='localhost'){localStorage.setItem('bs_lang','${lang}');localStorage.removeItem('bs_portal_lang');localStorage.removeItem('bs_admin_tab');localStorage.removeItem('bs_admin_subtabs');localStorage.removeItem('bs_portal_tab');localStorage.removeItem('bs_portal_subtabs');}`});
       await send('Page.navigate',{url:`http://localhost:${site}/`});
       await wait(250);
       await until(guest?`document.querySelector('#pTabs [data-ptab="more"]')!==null`:`document.querySelectorAll('button[data-tab]').length===12`);
       await until("document.readyState === 'complete' && !document.documentElement.classList.contains('bs-booting')");
       if(guest)await guestDirectory();
       await send('Page.removeScriptToEvaluateOnNewDocument',{identifier});
       if(process.argv[3]==='tools'){
         const change=(q,value,event='input')=>js(`(()=>{const n=document.querySelector(${JSON.stringify(q)});n.value=${JSON.stringify(value)};n.dispatchEvent(new Event('${event}',{bubbles:true}));})()`);
         const exists=q=>until('!!document.querySelector('+JSON.stringify(q)+')');
         const query=guest?(lang==='ru'?'Labyrinth Map':'Карта лабиринта'):(lang==='ru'?'Item Builder':'Конструктор предметов');
         assert.equal(await js("document.querySelectorAll('.pl-directory [data-ptab]').length"),guest?9:0);
         if(!guest)assert.equal(await js("document.querySelectorAll('[data-ptab]').length"),0);
         assert.equal(await js("document.querySelectorAll('[data-tab]').length"),guest?0:12);
         assert(await js(guest?"typeof itemBuilder==='undefined'":"typeof labyrinthMap==='undefined'"));
         await js("document.dispatchEvent(new KeyboardEvent('keydown',{bubbles:true,code:'KeyK',key:'k',ctrlKey:true}))");
         await until("document.querySelector('#studioJump').open");
         await change('#jumpQuery',query);
         await exists('#jumpList > :first-child');
         await click('#jumpList > :first-child');
         if(guest){
           await exists('.lm-route');
           const labHits = await js("performance.getEntriesByType('resource').filter(r=>r.name.includes('/api/labyrinth?')).length");
           await openGuest('core');
           await openGuest('labyrinth');
           await exists('.lm-route');
           assert.equal(await js("performance.getEntriesByType('resource').filter(r=>r.name.includes('/api/labyrinth?')).length"), labHits);
           await change('.lm input','2026-12-15','change');
           for(const tier of ['normal','cruel','merciless','uber']){
             await click('[data-tier="'+tier+'"]');
             for(const mode of ['shortest','shrines','keys']){
               await change('.lm select',mode,'change');
               await exists('.lm-route');
               await click('[data-room="1"]');
               assert(await js("document.querySelector('.lm-detail h3').textContent.startsWith('2 ·') && document.querySelectorAll('.lm aside > p').length===3 && document.querySelector('.lm time').textContent.length===8"));
             }
           }
         }else{
           await exists('#panelConsole #panelBuilder .ib-bases button');
           assert(await js("location.hash === '#server/tools/builder' && !!document.querySelector('#conSubBtnBuilder.active')"));
           const initial = await js("document.querySelectorAll('#panelBuilder *').length");
           console.log('[UI-1] Server catalog DOM', initial);
           assert(initial < 1500);
           await change('[data-search]','Shadowed Ring');
           await until("document.querySelector('.ib-bases .ib-base-name')?.textContent === 'Shadowed Ring'");
           await click('.ib-bases button');
           await exists('.ib-pool button:enabled');
           await click('.ib-pool button:enabled');
           await exists('.ib-selected input[type=range]:enabled');
           await change('.ib-selected input[type=range]:enabled','0');
           await click('[data-state=shaper]');
           await exists('.ib-tip[data-rarity=rare] strong');
           await exists('[data-save]:enabled');
           assert(await js("document.querySelector('.ib-tip').innerText.includes('Shadowed Ring') && document.querySelectorAll('.ib-lines').length>=2"));
           await change('.ib [data-label]',lang+width);
           await click('[data-save]');
           await until(`document.querySelector('[data-load]')?.textContent==='${lang}${width}'`);
           await click('[data-load]');
           await exists('[data-save]:enabled');
           await click('[data-copy]');
           await until("document.querySelectorAll('[data-load]').length>=2 && !document.querySelector('[data-copy]').disabled");
           await click('[data-import]');
           await change('.ib textarea','Rarity: Rare\nShadowed Ring\nItem Level: 82\n+100 to maximum Life\nCorrupted');
           await click('[data-parse]');
           await exists('.ib-tip .ib-corrupted');
           assert(await js("document.querySelector('.ib-tip').innerText.includes('82') && document.querySelector('.ib-tip').innerText.includes('+100 to maximum Life') && !document.querySelector('.ib-pool').innerText.includes('0x7d')"));
         }
         assert(await js("document.documentElement.scrollWidth<=innerWidth && [...document.querySelectorAll('.ib .card,.lm-body')].every(n=>n.scrollWidth<=n.clientWidth+1)"),'layout overflow '+site+' '+lang+' '+width);
         console.log('[Chrome]',site,lang,width,'OK');
         continue;
       }
       if(!guest){
         await until("typeof document.querySelector('[data-open=filter]')?.onclick==='function'");
         await click('#tabBtnLoot');
         await click('[data-open="filter"]');
         await until("!!document.querySelector('#panelLootFilter .lf-shift')");
         await click('.lf-weights');
         assert.equal(await js("document.querySelector('.lf-count').innerText"),'0');
         await click('.lf-weights');
         await checkWeights(lang,base);
         assert.equal(await js("!!document.querySelector('[data-lf-export-local]')"), true, 'Admin Filter Studio must expose export-local button');
         assert.equal(await js("document.querySelectorAll('.lf-theme-card').length"), 6, 'Admin Filter Studio must render 6 theme cards');
         assert(await js("document.querySelectorAll('.lf-entry svg.lf-mm-ico').length >= 1"), 'Admin Filter Studio must render SVG minimap icons');
         if (lang === 'en') {
           assert(!await js("/[а-яё]/i.test(document.querySelector('.lf')?.innerText || '')"), 'Admin Filter Studio must have 0 Cyrillic in EN');
         }
         console.log('[Chrome] admin',site,lang,width,'OK');
         continue;
       }
       assert.equal(await js("document.querySelectorAll('.pl-directory [data-ptab]').length"),9);
       await js(`document.dispatchEvent(new KeyboardEvent('keydown',{bubbles:true,code:'KeyK',key:'k',ctrlKey:true}))`);
       await until(`document.querySelector('#studioJump').open`);
       await js(`document.getElementById('jumpQuery').value='${lang==='ru'?'Loot Filter':'Фильтр лута'}';document.getElementById('jumpQuery').dispatchEvent(new Event('input'))`);
       await until(`document.getElementById('jumpList').firstElementChild!==null`);
       await click('#jumpList > :first-child');
       const exists=q=>until("!!document.querySelector("+JSON.stringify(q)+")");
       await exists('.lf-entry');
       const shell = () => js(`['#pHeader','#pTabs','#pReadOnlyBadge','#pFind','#pLangBtn'].map(q=>{
         const {x,y,width,height}=document.querySelector(q).getBoundingClientRect();
         return [x,y,width,height];
       })`);
       const geometry = await shell();
       assert(geometry.every(([, ,w,h])=>w>0 && h>0), 'Portal header must remain visible in filter');
       await checkWeights(lang,base);
       const filterHits = await js("performance.getEntriesByType('resource').filter(r=>r.name.endsWith('/api/filter/catalog')).length");
       await openGuest('core');
       assert.deepEqual(await shell(),geometry,'Portal header must not shift when leaving filter');
       await openGuest('filter');
       await exists('.lf-entry');
       assert(await js("performance.getEntriesByType('resource').filter(r=>r.name.endsWith('/api/filter/catalog')).length") > filterHits);
       assert(await js("document.querySelector('.lf-entry.lf-selected')?.innerText.includes('S Tier')"), 'First row S Tier must be auto-selected on open');
       assert.equal(await js("document.querySelectorAll('.lf-inspector input[type=color]').length"), 3, 'Inspector must render rule controls immediately on open');
       assert.equal(await js("!!document.querySelector('[data-lf-export-local]')"), false, 'Guest portal must hide export-local button');
       assert.equal(await js("!!document.querySelector('.lf-explain')"), false, 'External filter analysis belongs to the admin listener');
       assert.equal(await js("document.querySelectorAll('.lf-theme-card').length"), 6, 'Guest Filter Studio must render 6 theme cards');
       assert(await js("document.querySelectorAll('.lf-entry svg.lf-mm-ico').length >= 1"), 'Guest Filter Studio must render SVG minimap icons');
       assert(await js("document.querySelectorAll('.lf-member-pills .lf-pill').length >= 7"), 'Filter Studio must render quick tiering pills');
       if (lang === 'en') {
         assert(!await js("/[а-яё]/i.test(document.querySelector('.lf')?.innerText || '')"), 'Guest Filter Studio must have 0 Cyrillic in EN');
       }
       await click('.lf-theme-card[data-lf-theme="2"]');
       assert(await js("document.querySelector('.lf-theme-card[data-lf-theme=\"2\"]').classList.contains('lf-active')"), 'Theme card switches active theme');
       await click('.lf-theme-card[data-lf-theme="0"]');
       assert.equal(await js("document.querySelector('.lf-top input[type=text]')"), null, 'Rename input must be collapsed behind pencil button initially');
       const change=(q,value,event='input')=>js("(()=>{const n=document.querySelector("+JSON.stringify(q)+");n.value="+JSON.stringify(value)+";n.dispatchEvent(new Event('"+event+"',{bubbles:true}));})()");
       assert(await js("document.querySelector('.lf-top select').value==='0'"));
       await click('[data-lf-new]');
       await click('[data-lf-rename]');
       await exists('.lf-top input[type=text]');
       await change('.lf-top input[type=text]','LocalExile_Studio');
       await click('.lf-levels button:nth-child(4)');
       assert(await js("JSON.parse(localStorage.getItem('bs.filter.profiles.v2')).profiles.at(-1).config.strictness===3"));
       await click('.lf-levels button:nth-child(2)');
       assert(await js("Number(document.querySelector('.lf-count').innerText)>0"));
       await click('.lf-weights');
       assert.equal(await js("document.querySelector('.lf-count').innerText"),'0');
       await click('.lf-weights');
       await change('.lf-nav input','Chaos Orb');
       await click('.lf-entry');
       await exists('.lf-members select');
       assert.equal(await js("document.querySelectorAll('.lf-inspector input[type=color]').length"),3);
       await change('.lf-members select','3','change');
       assert.equal(await js("document.querySelector('.lf-selected button:last-child')?.dataset.visAction"), 'hide', 'Visible tier action button must offer Hide');
       assert.equal(await js("document.querySelector('.lf-inspector [data-inspector-vis]')?.dataset.inspectorVis"), 'true', 'Inspector must display visible=true before hiding');
       await click('.lf-selected button:last-child');
       await exists('.lf-selected .lf-off');
       assert.equal(await js("document.querySelector('.lf-selected .lf-off')?.dataset.visAction"), 'show', 'Hidden tier action button must offer Show');
       assert.equal(await js("document.querySelector('.lf-inspector [data-inspector-vis]')?.dataset.inspectorVis"), 'false', 'Inspector must display visible=false after hiding');
       await click('.lf-selected .lf-off');
       assert.equal(await js("document.querySelector('.lf-inspector [data-inspector-vis]')?.dataset.inspectorVis"), 'true', 'Inspector must display visible=true after re-showing');
       await change('.lf-nav input','');
       await click('.lf-entry:nth-child(5)');
       assert(await js("['.lf','.lf-top','.lf-body','.lf-inspector','body'].every(q=>{const n=document.querySelector(q);return n.scrollWidth<=n.clientWidth+1}) && new Set([...document.querySelector('.lf-grid').children].map(n=>n.offsetTop)).size===1"));
       const lfLayout = await js(`(() => {
         const grid = document.querySelector('.lf-grid')?.getBoundingClientRect();
         const dock = document.querySelector('.lf-dock')?.getBoundingClientRect();
         const sizeSel = document.querySelector('.lf-icon-grid')?.querySelectorAll('select')[2];
         const sizeOpts = sizeSel ? [...sizeSel.options].map(o => o.text) : [];
         const entryOv = getComputedStyle(document.querySelector('.lf-entry')).overflow;
         const groundOv = getComputedStyle(document.querySelector('.lf-inspector .lf-ground')).overflow;
         return {
           gridFits: !!grid && grid.bottom <= window.innerHeight + 2,
           dockVisible: !!dock && dock.bottom <= window.innerHeight + 2,
           sizeOpts,
           entryOv,
           groundOv
         };
       })()`);
       const expectedSizes = lang === 'ru' ? ['Крупная', 'Средняя', 'Малая'] : ['Large', 'Medium', 'Small'];
       assert(lfLayout.gridFits && lfLayout.dockVisible, 'Loot filter 3-col grid and dock must fit viewport: ' + JSON.stringify(lfLayout));
       assert.deepEqual(lfLayout.sizeOpts, expectedSizes, 'Icon size dropdown must be localized: ' + JSON.stringify(lfLayout));
       assert(lfLayout.entryOv === 'hidden' && lfLayout.groundOv === 'hidden', 'Beams must be clipped inside rows and preview: ' + JSON.stringify(lfLayout));
       const capture=async suffix=>{
         if(process.env.BS_SCREEN_DIR)screens.set(lang+width+suffix+'.jpg',Buffer.from((await send('Page.captureScreenshot',{format:'jpeg',quality:80})).data,'base64'));
       };
       await capture('');
       await click('.lf-check');
       await change('.lf textarea','Item Class: Stackable Currency\nRarity: Currency\nChaos Orb\n--------\nStack Size: 2/20');
       await until("document.querySelector('.lf-body').innerText.includes('C Tier') && !!document.querySelector('.lf-trace') && !!document.querySelector('.lf-reason-badge')");
       await click('.lf-preset-btn:nth-child(7)');
       await until("!!document.querySelector('.lf-trace') && document.querySelectorAll('.lf-sim-grid input').length >= 6");
       await change('.lf textarea','Item Class: Stackable Currency\nRarity: Currency\nChaos Orb\n--------\nStack Size: 2/20');
       await until("document.querySelector('.lf-body').innerText.includes('C Tier')");
       await click('.lf-body .lf-drop');
       await exists('.lf-selected .lf-on');
       await click('.lf-preview');
       await exists('.lf-ground .lf-drop');
       await click('.lf-body input[type=checkbox]');
       await until("document.querySelector('.lf output').textContent===''");
       assert(await js("document.querySelectorAll('.lf-body .lf-drop').length>=24 && document.querySelector('.lf-body').innerText.split('Mirror of Kalandra').length<=2"));
       await capture('preview');
       for(const scene of ['boss','campaign','all']){
         await change('.lf-body select',scene,'change');
         await exists('.lf-body .lf-drop');
       }
       await click('.lf-body .lf-drop');
       await exists('.lf-selected');
       await click('.lf-rules');
       await click('.lf-body button');
       await click('.lf-card button');
       await exists('.lf-inspector input[type=color]');
       await change('.lf-inspector input[type=color]','#124889');
       assert(await js("JSON.parse(localStorage.getItem('bs.filter.profiles.v2')).profiles.at(-1).config.rules[0].style.text[0]===18"));
       const count=downloads.length;
       await click('.lf-top .lf-primary');
       await until("document.querySelector('.lf output').textContent===''");
       await click('.lf-code');
       await until("document.querySelector('.lf dialog pre')?.textContent.includes('currency:3')");
       await js("document.querySelector('.lf dialog').close()");
       await click('.lf-import');
       await until("document.querySelector('.lf pre').textContent.includes('Priority Block')");
       await js(`(()=>{
         const file=document.querySelector('.lf dialog input[type=file]'),transfer=new DataTransfer();
         transfer.items.add(new File(['Show\\n    Class "Maps"\\n'],'original.filter',{type:'text/plain'}));
         file.files=transfer.files;file.dispatchEvent(new Event('change'));
       })()`);
       await until("document.querySelector('.lf textarea').value.includes('Maps')");
       await click('.lf dialog .lf-primary');
       for(let i=0;i<100&&downloads.length<count+2;i++)await wait(100);
       assert.equal(downloads.length,count+2);
       await js("document.querySelector('.lf dialog').close()");
       await click('[data-lf-dup]');
       assert(await js("JSON.parse(localStorage.getItem('bs.filter.profiles.v2')).profiles.at(-1).config.rules.length===1"));
       await click('[data-lf-del]');
       await until("document.querySelector('#bsConfirmDialog')?.open===true");
       await click('#bsConfirmOk');
       await until("!document.querySelector('#bsConfirmDialog')?.open");
       await change('.lf-top select','0','change');
       console.log('[Chrome]',site,lang,width,'OK');
     }
     if(process.argv[3]==='tools'){
       assert.equal(errors.length,0);
       console.log('[Chrome] tools: 0 console errors, 0 failed HTTP requests, 0 external requests');
       return;
     }
     assert(fs.readFileSync('LocalExile_Patched.filter','utf8').endsWith('Show\n    Class "Maps"\n'));
     assert(fs.readFileSync('LocalExile_Studio.filter','utf8').includes('Filter Studio'));
     assert.equal(errors.length,0);
     console.log('[Chrome] downloads',downloads.length,'errors',errors.length);
   }finally{console.log(errors.slice(0,5));}
 }finally{
   for(const [file,buf] of screens)fs.writeFileSync(path.join(process.env.BS_SCREEN_DIR,file),buf);
   if(send)await Promise.race([send('Browser.close').catch(()=>{}),wait(1500)]);
   await wait(700);
   if(chrome.exitCode===null)chrome.kill();
 }
}
process.exitCode=1;
main().then(()=>process.exit(0),e=>{console.error(e);process.exit(1);});
