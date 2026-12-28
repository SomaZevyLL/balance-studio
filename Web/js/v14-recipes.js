// Balance Studio V14-35 SSF Vendor recipes (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection / apiRequest().
const V14_RECIPES_I18N = {
  ru: {
    btn: 'Рецепты торговцев',
    title: 'Рецепты торговцев',
    main: 'Что отдать',
    second: 'Что получить',
    more: 'Остаток',
    on: 'Включить',
    preview: 'Примерить',
    refresh: 'Обновить',
    retry: 'Повторить',
    leaguesLbl: 'Соло-лиги',
    leaguesPh: 'Добавить лигу…',
    addLeague: 'Добавить',
    rulesTitle: 'Правила обмена',
    addRule: 'Новое правило',
    editRule: 'Изменить',
    deleteRule: 'Удалить',
    moveUp: 'Выше',
    moveDown: 'Ниже',
    applyRule: 'Применить',
    cancelRule: 'Отмена',
    ruleIdLbl: 'Код правила',
    ruleIdPh: 'например: wisdom-to-transmute',
    addInput: 'Добавить валюту',
    removeInput: 'Убрать',
    countLbl: 'Кол-во',
    thOrder: '№',
    thGive: 'Отдать',
    thGet: 'Получить',
    thActions: 'Действия',
    emptyRules: 'Правил обмена пока нет.',
    previewInputLbl: 'Тестовое предложение',
    runPreview: 'Рассчитать обмен',
    usedTitle: 'Списано',
    rewardsTitle: 'Выдано',
    leftTitle: 'Остаток',
    noneText: 'Нет',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правил',
    scopeNote: 'Правила действуют только для соло-персонажей в выбранных лигах. Остаток передаётся обычной продаже.',
    errLoad: 'Не удалось загрузить рецепты торговцев.',
    errSave: 'Не удалось сохранить рецепты торговцев.',
    errConflict: 'Конфликт правил или версия устарела. Проверьте дубли входов и обновите раздел.',
    errRuleId: 'Код правила: строчные латинские буквы, цифры и дефис (1…32).',
    errCount: (min, max) => `Количество должно быть целым от ${min} до ${max}.`,
    errNeedLeague: 'При включении укажите хотя бы одну лигу.',
    errPreview: 'Не удалось рассчитать обмен.',
    toastSaved: 'Рецепты торговцев сохранены.',
    loading: 'Загрузка рецептов торговцев…',
  },
  en: {
    btn: 'Vendor recipes',
    title: 'Vendor recipes',
    main: 'Give',
    second: 'Receive',
    more: 'Remaining',
    on: 'Enable',
    preview: 'Preview',
    refresh: 'Refresh',
    retry: 'Retry',
    leaguesLbl: 'SSF leagues',
    leaguesPh: 'Add league…',
    addLeague: 'Add',
    rulesTitle: 'Exchange rules',
    addRule: 'New rule',
    editRule: 'Edit',
    deleteRule: 'Delete',
    moveUp: 'Up',
    moveDown: 'Down',
    applyRule: 'Apply',
    cancelRule: 'Cancel',
    ruleIdLbl: 'Rule code',
    ruleIdPh: 'e.g. wisdom-to-transmute',
    addInput: 'Add currency',
    removeInput: 'Remove',
    countLbl: 'Count',
    thOrder: '#',
    thGive: 'Give',
    thGet: 'Receive',
    thActions: 'Actions',
    emptyRules: 'No vendor recipe rules yet.',
    previewInputLbl: 'Sample offer',
    runPreview: 'Calculate trade',
    usedTitle: 'Consumed',
    rewardsTitle: 'Rewards',
    leftTitle: 'Remaining',
    noneText: 'None',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules',
    scopeNote: 'Rules apply strictly to SSF characters in selected exact leagues. Unconsumed items remain for standard vendor sale.',
    errLoad: 'Could not load vendor recipes.',
    errSave: 'Could not save vendor recipes.',
    errConflict: 'Rule conflict or stale version. Check duplicate inputs and refresh this section.',
    errRuleId: 'Rule code: lowercase letters, digits and hyphen (1…32).',
    errCount: (min, max) => `Count must be an integer from ${min} to ${max}.`,
    errNeedLeague: 'Specify at least one league when enabling.',
    errPreview: 'Could not calculate trade preview.',
    toastSaved: 'Vendor recipes saved.',
    loading: 'Loading vendor recipes…',
  }
};

const v14Recipes = (() => {
  const VIEW_KEY = 'v1435';
  const SLUG = 'recipes';

  let mounted = false;
  let loaded = false;
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let reqGen = 0;
  let prevGen = 0;
  let saving = false;
  let loadFailed = false;
  let previewOpen = false;
  let meta = { bases: [], leagues: [], maxRules: 32, maxInputs: 4, maxInputCount: 100 };

  let draft = { enabled: false, leagues: [], rules: [] };
  let last = { enabled: false, leagues: [], rules: [] };
  let editor = null; // { index: -1 for new or rule index, id, inputs: [{base,count}], output: {base,count}, error }
  let previewOffer = [];
  let previewResult = null;
  let previewError = '';
  let navWired = false;
  const ui = {};

  function cloneConfig(src) {
    return {
      enabled: Boolean(src?.enabled),
      leagues: Array.isArray(src?.leagues) ? [...src.leagues] : [],
      rules: Array.isArray(src?.rules)
        ? src.rules.map(r => ({
          id: String(r.id || ''),
          inputs: Array.isArray(r.inputs) ? r.inputs.map(i => ({ base: String(i.base || ''), count: Number(i.count || 1) })) : [],
          output: { base: String(r.output?.base || ''), count: Number(r.output?.count || 1) },
        }))
        : [],
    };
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function L() {
    return V14_RECIPES_I18N[curLang()] || V14_RECIPES_I18N.ru;
  }

  function cancelLocalRequest() {
    if (localCtrl) {
      try { localCtrl.abort(); } catch {}
      localCtrl = null;
    }
  }

  function makeLocalSignal() {
    cancelLocalRequest();
    if (typeof AbortController === 'undefined') return viewSignal;
    localCtrl = new AbortController();
    if (viewSignal) {
      if (viewSignal.aborted) localCtrl.abort();
      else if (typeof viewSignal.addEventListener === 'function') {
        const ctrl = localCtrl;
        viewSignal.addEventListener('abort', () => { try { ctrl.abort(); } catch {} }, { once: true });
      }
    }
    return localCtrl.signal;
  }

  function flatSnapshot(cfg) {
    return {
      enabled: Boolean(cfg.enabled),
      leaguesJson: JSON.stringify([...cfg.leagues].sort()),
      rulesJson: JSON.stringify(cfg.rules),
    };
  }

  function isDirty() {
    const a = flatSnapshot(draft);
    const b = flatSnapshot(last);
    return a.enabled !== b.enabled || a.leaguesJson !== b.leaguesJson || a.rulesJson !== b.rulesJson;
  }

  function baseNameOf(id) {
    const bases = Array.isArray(meta?.bases) ? meta.bases : [];
    const hit = bases.find(b => b.id === id);
    return hit ? hit.name : id;
  }

  function maxStackOf(id) {
    const bases = Array.isArray(meta?.bases) ? meta.bases : [];
    const hit = bases.find(b => b.id === id);
    return hit ? Math.max(1, Number(hit.maxStack || 20)) : 40;
  }

  function firstBaseId() {
    const bases = Array.isArray(meta?.bases) ? meta.bases : [];
    return bases.length ? bases[0].id : 'Metadata/Items/Currency/CurrencyIdentification';
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navWired = true;
    studioNav.register(VIEW_KEY, {
      async save() {
        await saveChanges();
      },
      async discard() {
        draft = cloneConfig(last);
        editor = null;
        paint();
        if (typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
      }
    });
  }

  function notifyChanged() {
    paintStatus();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
  }

  function formatIngredientList(list) {
    return list.map(i => `${i.count}× ${baseNameOf(i.base)}`).join(' + ');
  }

  function paintStatus() {
    const d = L();
    if (ui.onCb) { ui.onCb.checked = draft.enabled; ui.onCb.disabled = saving; }
    if (ui.statusBadge) {
      ui.statusBadge.textContent = !draft.enabled
        ? d.statusOff
        : (draft.leagues.length > 0 && draft.rules.length > 0) ? d.statusOn : d.statusIdle;
    }
  }

  function paintLeagues() {
    const d = L();
    if (!ui.leagueChips) return;
    const chips = draft.leagues.map((lg, idx) => {
      const chip = document.createElement('span');
      chip.className = 'badge';
      chip.style.display = 'inline-flex';
      chip.style.alignItems = 'center';
      chip.style.gap = '4px';
      const txt = document.createElement('span');
      txt.textContent = lg;
      const rm = document.createElement('button');
      rm.type = 'button';
      rm.className = 'btn-sm';
      rm.textContent = '×';
      rm.setAttribute('aria-label', d.removeInput + ' ' + lg);
      rm.onclick = () => {
        draft.leagues.splice(idx, 1);
        paintLeagues();
        notifyChanged();
      };
      chip.append(txt, rm);
      return chip;
    });
    ui.leagueChips.replaceChildren(...chips);

    if (ui.leagueSuggest) {
      const avail = Array.isArray(meta?.leagues) ? meta.leagues : [];
      ui.leagueSuggest.replaceChildren(...avail.map(lg => {
        const opt = document.createElement('option');
        opt.value = lg;
        return opt;
      }));
    }
  }

  function paintRules() {
    const d = L();
    if (!ui.rulesBody) return;
    if (draft.rules.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'field-hint';
      td.textContent = d.emptyRules;
      tr.append(td);
      ui.rulesBody.replaceChildren(tr);
      return;
    }

    const rows = draft.rules.map((rule, idx) => {
      const tr = document.createElement('tr');
      const tdIdx = document.createElement('td');
      tdIdx.textContent = String(idx + 1);
      const tdGive = document.createElement('td');
      tdGive.textContent = formatIngredientList(rule.inputs);
      const tdGet = document.createElement('td');
      tdGet.textContent = `${rule.output.count}× ${baseNameOf(rule.output.base)}`;
      const tdAct = document.createElement('td');
      const tools = document.createElement('div');
      tools.className = 'v14-tools';

      const upBtn = document.createElement('button');
      upBtn.type = 'button';
      upBtn.className = 'btn-sm';
      upBtn.textContent = d.moveUp;
      upBtn.disabled = idx === 0 || saving;
      upBtn.onclick = () => {
        const tmp = draft.rules[idx - 1];
        draft.rules[idx - 1] = draft.rules[idx];
        draft.rules[idx] = tmp;
        paintRules();
        notifyChanged();
      };

      const downBtn = document.createElement('button');
      downBtn.type = 'button';
      downBtn.className = 'btn-sm';
      downBtn.textContent = d.moveDown;
      downBtn.disabled = idx === draft.rules.length - 1 || saving;
      downBtn.onclick = () => {
        const tmp = draft.rules[idx + 1];
        draft.rules[idx + 1] = draft.rules[idx];
        draft.rules[idx] = tmp;
        paintRules();
        notifyChanged();
      };

      const editBtn = document.createElement('button');
      editBtn.type = 'button';
      editBtn.className = 'btn-sm';
      editBtn.textContent = d.editRule;
      editBtn.disabled = saving;
      editBtn.onclick = () => {
        editor = {
          index: idx,
          id: rule.id,
          inputs: rule.inputs.map(i => ({ base: i.base, count: String(i.count) })),
          output: { base: rule.output.base, count: String(rule.output.count) },
          error: '',
        };
        paintEditor();
      };

      const delBtn = document.createElement('button');
      delBtn.type = 'button';
      delBtn.className = 'btn-sm';
      delBtn.textContent = d.deleteRule;
      delBtn.disabled = saving;
      delBtn.onclick = () => {
        draft.rules.splice(idx, 1);
        if (editor && editor.index === idx) editor = null;
        paintRules();
        paintEditor();
        notifyChanged();
      };

      tools.append(upBtn, downBtn, editBtn, delBtn);
      tdAct.append(tools);
      tr.append(tdIdx, tdGive, tdGet, tdAct);
      return tr;
    });

    ui.rulesBody.replaceChildren(...rows);
  }

  function makeBaseSelect(selectedVal, onChange) {
    const sel = document.createElement('select');
    const bases = Array.isArray(meta?.bases) ? meta.bases : [];
    for (const b of bases) {
      const opt = document.createElement('option');
      opt.value = b.id;
      opt.textContent = b.name;
      if (b.id === selectedVal) opt.selected = true;
      sel.append(opt);
    }
    sel.onchange = () => onChange(sel.value);
    return sel;
  }

  function paintEditor() {
    const d = L();
    if (!ui.editorBox) return;
    ui.editorBox.hidden = !editor;
    if (!editor) {
      ui.editorBox.replaceChildren();
      return;
    }

    const head = document.createElement('div');
    head.className = 'v14-tools';
    const idLbl = document.createElement('label');
    idLbl.setAttribute('for', 'v1435RuleId');
    idLbl.textContent = d.ruleIdLbl;
    const idIn = document.createElement('input');
    idIn.type = 'text';
    idIn.id = 'v1435RuleId';
    idIn.placeholder = d.ruleIdPh;
    idIn.maxLength = 32;
    idIn.value = editor.id;
    idIn.oninput = () => { editor.id = idIn.value.trim(); };
    head.append(idLbl, idIn);

    const inputsTitle = document.createElement('strong');
    inputsTitle.textContent = d.main;
    const inputsWrap = document.createElement('div');
    editor.inputs.forEach((inp, iIdx) => {
      const row = document.createElement('div');
      row.className = 'v14-tools';
      const sel = makeBaseSelect(inp.base, val => { inp.base = val; });
      const cnt = document.createElement('input');
      cnt.type = 'number';
      cnt.min = '1';
      cnt.max = String(meta?.maxInputCount || 100);
      cnt.step = '1';
      cnt.value = inp.count;
      cnt.setAttribute('aria-label', d.countLbl);
      cnt.oninput = () => { inp.count = cnt.value; };
      const rm = document.createElement('button');
      rm.type = 'button';
      rm.className = 'btn-sm';
      rm.textContent = d.removeInput;
      rm.disabled = editor.inputs.length <= 1;
      rm.onclick = () => { editor.inputs.splice(iIdx, 1); paintEditor(); };
      row.append(sel, cnt, rm);
      inputsWrap.append(row);
    });

    const addInpBtn = document.createElement('button');
    addInpBtn.type = 'button';
    addInpBtn.className = 'btn-sm';
    addInpBtn.textContent = d.addInput;
    addInpBtn.disabled = editor.inputs.length >= (meta?.maxInputs || 4);
    addInpBtn.onclick = () => {
      editor.inputs.push({ base: firstBaseId(), count: '1' });
      paintEditor();
    };

    const outTitle = document.createElement('strong');
    outTitle.textContent = d.second;
    const outRow = document.createElement('div');
    outRow.className = 'v14-tools';
    const outSel = makeBaseSelect(editor.output.base, val => { editor.output.base = val; });
    const outCnt = document.createElement('input');
    outCnt.type = 'number';
    outCnt.min = '1';
    outCnt.max = String(maxStackOf(editor.output.base));
    outCnt.step = '1';
    outCnt.value = editor.output.count;
    outCnt.setAttribute('aria-label', d.countLbl);
    outCnt.oninput = () => { editor.output.count = outCnt.value; };
    outRow.append(outSel, outCnt);

    const errP = document.createElement('div');
    errP.className = 'field-hint';
    errP.style.color = 'var(--danger)';
    errP.setAttribute('role', 'alert');
    errP.hidden = !editor.error;
    errP.textContent = editor.error;

    const actions = document.createElement('div');
    actions.className = 'v14-tools';
    const applyBtn = document.createElement('button');
    applyBtn.type = 'button';
    applyBtn.className = 'btn-sm';
    applyBtn.id = 'v1435ApplyRuleBtn';
    applyBtn.textContent = d.applyRule;
    applyBtn.onclick = () => commitEditor();
    const cancelBtn = document.createElement('button');
    cancelBtn.type = 'button';
    cancelBtn.className = 'btn-sm';
    cancelBtn.textContent = d.cancelRule;
    cancelBtn.onclick = () => { editor = null; paintEditor(); };
    actions.append(applyBtn, cancelBtn);

    ui.editorBox.replaceChildren(head, inputsTitle, inputsWrap, addInpBtn, outTitle, outRow, errP, actions);
  }

  function commitEditor() {
    if (!editor) return;
    const d = L();
    if (!/^[a-z0-9-]{1,32}$/.test(editor.id)) {
      editor.error = d.errRuleId;
      paintEditor();
      return;
    }
    const maxIn = Number(meta?.maxInputCount || 100);
    const inputs = [];
    for (const inp of editor.inputs) {
      if (!/^\d+$/.test(String(inp.count).trim())) {
        editor.error = d.errCount(1, maxIn);
        paintEditor();
        return;
      }
      const c = Number(inp.count);
      if (!Number.isInteger(c) || c < 1 || c > maxIn) {
        editor.error = d.errCount(1, maxIn);
        paintEditor();
        return;
      }
      inputs.push({ base: inp.base, count: c });
    }
    const maxOut = maxStackOf(editor.output.base);
    if (!/^\d+$/.test(String(editor.output.count).trim())) {
      editor.error = d.errCount(1, maxOut);
      paintEditor();
      return;
    }
    const outCount = Number(editor.output.count);
    if (!Number.isInteger(outCount) || outCount < 1 || outCount > maxOut) {
      editor.error = d.errCount(1, maxOut);
      paintEditor();
      return;
    }

    const built = { id: editor.id, inputs, output: { base: editor.output.base, count: outCount } };
    if (editor && editor.index >= 0) draft.rules[editor.index] = built;
    else draft.rules.push(built);
    editor = null;
    paintRules();
    paintEditor();
    notifyChanged();
  }

  function paintPreview() {
    const d = L();
    if (!ui.previewBox) return;
    ui.previewBox.open = previewOpen;
    if (!ui.previewBody) return;

    const offerRows = document.createElement('div');
    previewOffer.forEach((st, idx) => {
      const row = document.createElement('div');
      row.className = 'v14-tools';
      const sel = makeBaseSelect(st.base, val => { st.base = val; });
      const cnt = document.createElement('input');
      cnt.type = 'number';
      cnt.min = '1';
      cnt.max = '10000';
      cnt.step = '1';
      cnt.value = String(st.count);
      cnt.oninput = () => { st.count = cnt.value; };
      const rm = document.createElement('button');
      rm.type = 'button';
      rm.className = 'btn-sm';
      rm.textContent = d.removeInput;
      rm.onclick = () => { previewOffer.splice(idx, 1); paintPreview(); };
      row.append(sel, cnt, rm);
      offerRows.append(row);
    });

    const addStackBtn = document.createElement('button');
    addStackBtn.type = 'button';
    addStackBtn.className = 'btn-sm';
    addStackBtn.textContent = d.addInput;
    addStackBtn.onclick = () => { previewOffer.push({ base: firstBaseId(), count: '1' }); paintPreview(); };

    const runBtn = document.createElement('button');
    runBtn.type = 'button';
    runBtn.className = 'btn-sm';
    runBtn.id = 'v1435RunPreviewBtn';
    runBtn.textContent = d.runPreview;
    runBtn.onclick = () => runPreview();

    const pTools = document.createElement('div');
    pTools.className = 'v14-tools';
    pTools.append(addStackBtn, runBtn);

    const errP = document.createElement('div');
    errP.className = 'field-hint';
    errP.style.color = 'var(--danger)';
    errP.setAttribute('role', 'alert');
    errP.hidden = !previewError;
    errP.textContent = previewError;

    const outWrap = document.createElement('div');
    outWrap.id = 'v1435PreviewOut';
    if (previewResult) {
      const usedP = document.createElement('div');
      usedP.textContent = d.usedTitle + ': ' + (previewResult.used?.length ? previewResult.used.map(x => `${x.count}× ${x.name}`).join(', ') : d.noneText);
      const rewP = document.createElement('div');
      rewP.textContent = d.rewardsTitle + ': ' + (previewResult.rewards?.length ? previewResult.rewards.map(x => `${x.count}× ${x.name}`).join(', ') : d.noneText);
      const leftP = document.createElement('div');
      leftP.textContent = d.leftTitle + ': ' + (previewResult.left?.length ? previewResult.left.map(x => `${x.count}× ${x.name}`).join(', ') : d.noneText);
      outWrap.append(usedP, rewP, leftP);
    }

    ui.previewBody.replaceChildren(offerRows, pTools, errP, outWrap);
  }

  async function runPreview() {
    if (typeof apiRequest !== 'function') return;
    const d = L();
    const myGen = ++prevGen;
    const sig = makeLocalSignal();
    previewError = '';
    const offered = previewOffer
      .filter(s => /^\d+$/.test(String(s.count).trim()) && Number(s.count) > 0)
      .map(s => ({ base: s.base, count: Number(s.count) }));
    const res = await apiRequest('/api/v14/recipes/preview', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ config: cloneConfig(draft), offered }),
      signal: sig,
    });
    if (myGen !== prevGen || sig?.aborted) return;
    if (!res || !res.ok || !res.data || res.data.ok === false) {
      previewResult = null;
      previewError = res?.message || d.errPreview;
      paintPreview();
      return;
    }
    previewResult = res.data;
    paintPreview();
  }

  function paint() {
    const d = L();
    if (!ui.root) return;
    if (ui.titleEl) ui.titleEl.textContent = d.title;
    if (ui.onLbl) ui.onLbl.textContent = d.on;
    if (ui.tryBtn) ui.tryBtn.textContent = d.preview;
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.scopeNote) ui.scopeNote.textContent = d.scopeNote;
    if (ui.leagueLbl) ui.leagueLbl.textContent = d.leaguesLbl;
    if (ui.leagueIn) ui.leagueIn.placeholder = d.leaguesPh;
    if (ui.addLeagueBtn) ui.addLeagueBtn.textContent = d.addLeague;
    if (ui.rulesTitle) ui.rulesTitle.textContent = d.rulesTitle;
    if (ui.addRuleBtn) ui.addRuleBtn.textContent = d.addRule;
    if (ui.thOrder) ui.thOrder.textContent = d.thOrder;
    if (ui.thGive) ui.thGive.textContent = d.main;
    if (ui.thGet) ui.thGet.textContent = d.second;
    if (ui.thActions) ui.thActions.textContent = d.thActions;
    if (ui.moreSummary) ui.moreSummary.textContent = d.more;
    if (ui.errBox) {
      ui.errBox.hidden = !loadFailed;
      if (loadFailed) {
        const msg = document.createElement('span');
        msg.textContent = d.errLoad;
        const retry = document.createElement('button');
        retry.type = 'button';
        retry.className = 'btn-sm';
        retry.id = 'v1435RetryBtn';
        retry.textContent = d.retry;
        retry.onclick = () => loadData();
        ui.errBox.replaceChildren(msg, retry);
      }
    }
    paintStatus();
    paintLeagues();
    paintRules();
    paintEditor();
    paintPreview();
  }

  async function loadData(preserveDraft = false) {
    if (!mounted) return;
    const myGen = ++reqGen;
    const sig = makeLocalSignal();
    loadFailed = false;
    if (ui.statusBadge && !loaded) ui.statusBadge.textContent = L().loading;
    const res = await BS14.getSection(SLUG, {
      query: { lang: curLang() },
      signal: sig,
      isCurrent: () => active && myGen === reqGen,
    });
    if (myGen !== reqGen || sig?.aborted) return;
    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      paint();
      return;
    }
    if (res.data.meta) meta = res.data.meta;
    const server = cloneConfig(res.data.config);
    last = cloneConfig(server);
    if (!loaded || (!preserveDraft && !isDirty())) {
      draft = cloneConfig(server);
      loaded = true;
      if (previewOffer.length === 0) previewOffer.push({ base: firstBaseId(), count: '5' });
      if (typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
        studioNav.baseline(VIEW_KEY, () => flatSnapshot(draft));
      }
    }
    paint();
    if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') {
      studioNav.syncUnsavedBar();
    }
  }

  async function saveChanges() {
    if (saving || !loaded) return;
    const d = L();
    if (draft.enabled && draft.leagues.length === 0) {
      if (typeof bsToast === 'function') bsToast(d.errNeedLeague, 'err');
      return;
    }
    saving = true;
    paintStatus();
    try {
      const payload = cloneConfig(draft);
      const res = await BS14.saveSection(SLUG, payload);
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const msg = res?.conflict ? d.errConflict : (res?.message || d.errSave);
        if (typeof bsToast === 'function') bsToast(msg, 'err');
        return;
      }
      if (res.data.meta) meta = res.data.meta;
      const accepted = cloneConfig(res.data.config || payload);
      last = cloneConfig(accepted);
      draft = cloneConfig(accepted);
      if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
        studioNav.patchBaseline(VIEW_KEY, flatSnapshot(accepted));
      }
      if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') {
        studioNav.syncUnsavedBar();
      }
      if (typeof bsToast === 'function') bsToast(d.toastSaved, 'ok');
      paint();
    } finally {
      saving = false;
      paintStatus();
    }
  }

  function mount(root) {
    if (mounted) return;
    mounted = true;
    ui.root = root;
    wireNav();

    let titleEl = root.querySelector('#v1435Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1435Title';
      titleEl.setAttribute('tabindex', '-1');
      root.append(titleEl);
    }
    ui.titleEl = titleEl;

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    const onWrap = document.createElement('label');
    onWrap.style.display = 'inline-flex';
    onWrap.style.alignItems = 'center';
    onWrap.style.gap = '6px';
    const onCb = document.createElement('input');
    onCb.type = 'checkbox';
    onCb.className = 'bs-toggle';
    onCb.id = 'v1435On';
    onCb.onchange = () => { draft.enabled = onCb.checked; notifyChanged(); };
    const onLbl = document.createElement('span');
    onWrap.append(onCb, onLbl);

    const statusBadge = document.createElement('span');
    statusBadge.className = 'badge';
    statusBadge.id = 'v1435Status';
    statusBadge.setAttribute('role', 'status');

    const tryBtn = document.createElement('button');
    tryBtn.type = 'button';
    tryBtn.className = 'btn-sm';
    tryBtn.id = 'v1435TryBtn';
    tryBtn.onclick = () => { previewOpen = !previewOpen; paintPreview(); if (previewOpen && ui.previewBody) ui.previewBox.open = true; };

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1435RefreshBtn';
    refreshBtn.onclick = () => loadData(true);

    topTools.append(onWrap, statusBadge, tryBtn, refreshBtn);

    const scopeNote = document.createElement('p');
    scopeNote.className = 'studio-explainer';

    const errBox = document.createElement('div');
    errBox.className = 'v14-tools warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;

    const leagueTools = document.createElement('div');
    leagueTools.className = 'v14-tools';
    leagueTools.style.marginTop = '8px';
    const leagueLbl = document.createElement('label');
    leagueLbl.setAttribute('for', 'v1435LeagueIn');
    const leagueIn = document.createElement('input');
    leagueIn.type = 'text';
    leagueIn.id = 'v1435LeagueIn';
    leagueIn.maxLength = 64;
    leagueIn.setAttribute('list', 'v1435LeagueList');
    const leagueSuggest = document.createElement('datalist');
    leagueSuggest.id = 'v1435LeagueList';
    const addLeagueBtn = document.createElement('button');
    addLeagueBtn.type = 'button';
    addLeagueBtn.className = 'btn-sm';
    addLeagueBtn.onclick = () => {
      const val = String(leagueIn.value || '').trim();
      if (!val || draft.leagues.length >= 16) return;
      if (!draft.leagues.some(x => x.toLowerCase() === val.toLowerCase())) {
        draft.leagues.push(val);
        leagueIn.value = '';
        paintLeagues();
        notifyChanged();
      }
    };
    const leagueChips = document.createElement('div');
    leagueChips.className = 'v14-tools';
    leagueTools.append(leagueLbl, leagueIn, leagueSuggest, addLeagueBtn, leagueChips);

    const rulesHead = document.createElement('div');
    rulesHead.className = 'v14-tools';
    rulesHead.style.marginTop = '12px';
    const rulesTitle = document.createElement('h3');
    rulesTitle.style.margin = '0';
    const addRuleBtn = document.createElement('button');
    addRuleBtn.type = 'button';
    addRuleBtn.className = 'btn-sm';
    addRuleBtn.id = 'v1435AddRuleBtn';
    addRuleBtn.onclick = () => {
      const b = firstBaseId();
      const outB = (meta?.bases?.[1]?.id) || b;
      editor = {
        index: -1,
        id: 'rule-' + (draft.rules.length + 1),
        inputs: [{ base: b, count: '3' }],
        output: { base: outB, count: '1' },
        error: '',
      };
      paintEditor();
    };
    rulesHead.append(rulesTitle, addRuleBtn);

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');
    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const hr = document.createElement('tr');
    const thOrder = document.createElement('th'); thOrder.scope = 'col';
    const thGive = document.createElement('th'); thGive.scope = 'col'; thGive.id = 'v1435Main';
    const thGet = document.createElement('th'); thGet.scope = 'col'; thGet.id = 'v1435Second';
    const thActions = document.createElement('th'); thActions.scope = 'col';
    hr.append(thOrder, thGive, thGet, thActions);
    thead.append(hr);
    const rulesBody = document.createElement('tbody');
    rulesBody.id = 'v1435Rows';
    table.append(thead, rulesBody);
    region.append(table);

    const editorBox = document.createElement('div');
    editorBox.className = 'v14-card';
    editorBox.id = 'v1435Editor';
    editorBox.style.marginTop = '12px';
    editorBox.hidden = true;

    const previewBox = document.createElement('details');
    previewBox.className = 'v14-card';
    previewBox.id = 'v1435PreviewBox';
    previewBox.style.marginTop = '12px';
    previewBox.ontoggle = () => {
      previewOpen = previewBox.open;
    };
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1435More';
    moreSummary.style.cursor = 'pointer';
    moreSummary.style.fontWeight = '600';
    const previewBody = document.createElement('div');
    previewBody.style.marginTop = '8px';
    previewBox.append(moreSummary, previewBody);

    root.append(topTools, scopeNote, errBox, leagueTools, rulesHead, region, editorBox, previewBox);

    ui.onCb = onCb;
    ui.onLbl = onLbl;
    ui.statusBadge = statusBadge;
    ui.tryBtn = tryBtn;
    ui.refreshBtn = refreshBtn;
    ui.scopeNote = scopeNote;
    ui.errBox = errBox;
    ui.leagueLbl = leagueLbl;
    ui.leagueIn = leagueIn;
    ui.leagueSuggest = leagueSuggest;
    ui.addLeagueBtn = addLeagueBtn;
    ui.leagueChips = leagueChips;
    ui.rulesTitle = rulesTitle;
    ui.addRuleBtn = addRuleBtn;
    ui.thOrder = thOrder;
    ui.thGive = thGive;
    ui.thGet = thGet;
    ui.thActions = thActions;
    ui.rulesBody = rulesBody;
    ui.editorBox = editorBox;
    ui.previewBox = previewBox;
    ui.moreSummary = moreSummary;
    ui.previewBody = previewBody;

    paint();
  }

  function enter(_root, signal) {
    active = true;
    viewSignal = signal;
    loadData(isDirty());
  }

  function localize() {
    if (!mounted) return;
    paint();
    if (active && loaded) loadData(true);
  }

  function leave() {
    active = false;
    cancelLocalRequest();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'gamba',
      key: 'recipes',
      title: { ru: V14_RECIPES_I18N.ru.btn, en: V14_RECIPES_I18N.en.btn },
      desc: { ru: 'Правила обмена валют у торговцев в соло-лиге', en: 'SSF vendor currency exchange recipes' },
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    getState: () => ({ loaded, active, dirty: isDirty(), draft: cloneConfig(draft), meta }),
    isDirty,
    discard: () => {
      draft = cloneConfig(last);
      editor = null;
      paint();
      if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    },
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Recipes = v14Recipes;
