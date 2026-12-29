// Balance Studio V14-35 SSF Vendor recipes (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection / apiRequest().
const V14_RECIPES_I18N = {
  ru: {
    btn: 'Рецепты торговцев',
    title: 'Рецепты торговцев',
    desc: 'Правила обмена валют у торговцев в соло-лигах: «Отдаёте → Получаете → Остаток» и встроенный предпросмотр без сохранения.',
    main: 'Отдаёте',
    second: 'Получаете',
    more: 'Остаток',
    on: 'Включить',
    refresh: 'Обновить',
    retry: 'Повторить',
    leaguesCardTitle: 'Соло-лиги',
    leaguesCardDesc: 'Рецепты действуют только для соло-персонажей в указанных лигах.',
    leaguesLbl: 'Добавить соло-лигу',
    leaguesPh: 'Введите точное название лиги…',
    addLeague: 'Добавить',
    leaguesEmpty: 'Лиги ещё не выбраны.',
    rulesTitle: 'Правила обмена',
    rulesDesc: 'Порядок правил определяет приоритет срабатывания у торговца (до 32 правил).',
    addRule: 'Новое правило',
    editRule: 'Изменить',
    deleteRule: 'Удалить',
    moveUp: 'Выше',
    moveDown: 'Ниже',
    applyRule: 'Применить в черновик',
    cancelRule: 'Отмена',
    editorNewTitle: 'Новое правило обмена',
    editorEditTitle: idx => `Редактирование правила #${idx + 1}`,
    ruleIdLbl: 'Код правила',
    ruleIdPh: 'например: wisdom-to-transmute',
    addInput: 'Добавить валюту',
    removeInput: 'Убрать',
    countLbl: 'Кол-во',
    maxStackPill: n => `стопка ≤${n}`,
    maxOutPill: n => `макс. ${n} (стопка)`,
    remainingRuleNote: 'Неиспользованные предметы из окна продажи не пропадают — они передаются в обычный обмен торговца.',
    thOrder: '№',
    thGive: 'Отдаёте',
    thGet: 'Получаете',
    thActions: 'Действия',
    emptyRules: 'Правил обмена пока нет.',
    previewCardTitle: 'Встроенный предпросмотр обмена (без сохранения)',
    previewCardDesc: 'Проверяет текущий несохранённый черновик правил на тестовом предложении торговцу.',
    runPreview: 'Рассчитать обмен',
    usedTitle: 'Списано по правилам',
    rewardsTitle: 'Выдано по правилам',
    leftTitle: 'Передано обычной продаже',
    previewIdle: 'Нажмите «Рассчитать обмен», чтобы увидеть результат по текущему черновику.',
    noneText: 'Нет',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правил или лиг',
    liveTitle: 'Живой итог рецептов SSF',
    liveBase: 'База: стандартные рецепты торговцев',
    liveMetricLeagues: 'Соло-лиги',
    liveMetricRules: 'Правила обмена',
    liveMetricPreview: 'Последний расчёт',
    livePreviewNone: 'Ещё не запускался',
    livePreviewOk: (r, l) => `Наград: ${r} · Остаток: ${l}`,
    liveDisabledSub: 'Раздел выключен — действуют обычные рецепты',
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
    desc: 'SSF vendor currency exchange rules: "Give → Receive → Remaining" flow and built-in preview without saving.',
    main: 'Give',
    second: 'Receive',
    more: 'Remaining',
    on: 'Enable',
    refresh: 'Refresh',
    retry: 'Retry',
    leaguesCardTitle: 'SSF leagues',
    leaguesCardDesc: 'Rules apply strictly to SSF characters in the listed exact leagues.',
    leaguesLbl: 'Add SSF league',
    leaguesPh: 'Enter exact league name…',
    addLeague: 'Add',
    leaguesEmpty: 'No leagues selected yet.',
    rulesTitle: 'Exchange rules',
    rulesDesc: 'Rule order determines vendor matching priority (up to 32 rules).',
    addRule: 'New rule',
    editRule: 'Edit',
    deleteRule: 'Delete',
    moveUp: 'Up',
    moveDown: 'Down',
    applyRule: 'Apply to draft',
    cancelRule: 'Cancel',
    editorNewTitle: 'New exchange rule',
    editorEditTitle: idx => `Edit rule #${idx + 1}`,
    ruleIdLbl: 'Rule code',
    ruleIdPh: 'e.g. wisdom-to-transmute',
    addInput: 'Add currency',
    removeInput: 'Remove',
    countLbl: 'Count',
    maxStackPill: n => `stack ≤${n}`,
    maxOutPill: n => `max ${n} (stack)`,
    remainingRuleNote: 'Unconsumed items in the vendor window are never lost — they continue to standard vendor sell.',
    thOrder: '#',
    thGive: 'Give',
    thGet: 'Receive',
    thActions: 'Actions',
    emptyRules: 'No vendor recipe rules yet.',
    previewCardTitle: 'Built-in trade preview (no save needed)',
    previewCardDesc: 'Evaluates your current unsaved draft rules against a sample vendor offer.',
    runPreview: 'Calculate trade',
    usedTitle: 'Consumed by rules',
    rewardsTitle: 'Granted by rules',
    leftTitle: 'Passed to normal sale',
    previewIdle: 'Click Calculate trade to preview your current draft without saving.',
    noneText: 'None',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules or leagues',
    liveTitle: 'Live SSF recipes summary',
    liveBase: 'Base: standard vendor recipes',
    liveMetricLeagues: 'SSF leagues',
    liveMetricRules: 'Exchange rules',
    liveMetricPreview: 'Last preview',
    livePreviewNone: 'Not run yet',
    livePreviewOk: (r, l) => `Rewards: ${r} · Left: ${l}`,
    liveDisabledSub: 'Section disabled — standard recipes apply',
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
    if (!loaded) return false;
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

  function discardDraft() {
    draft = cloneConfig(last);
    editor = null;
    paint();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navWired = true;
    studioNav.register(VIEW_KEY, {
      async save() {
        await saveChanges();
      },
      async discard() {
        discardDraft();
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
    const maxRules = Number(meta?.maxRules || 32);
    const activeReady = draft.leagues.length > 0 && draft.rules.length > 0;

    if (ui.hdr) {
      if (ui.hdr.onInput) {
        ui.hdr.onInput.checked = draft.enabled;
        ui.hdr.onInput.disabled = saving;
      }
      if (!loaded) ui.hdr.setStatus(d.loading, '');
      else if (!draft.enabled) ui.hdr.setStatus(d.statusOff, '');
      else if (activeReady) ui.hdr.setStatus(d.statusOn, 'ok');
      else ui.hdr.setStatus(d.statusIdle, 'warn');
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: true, saving });
    }

    if (ui.leaguesCard) ui.leaguesCard.setEditCount(draft.leagues.length);
    if (ui.rulesCard) ui.rulesCard.setEditCount(draft.rules.length);
    if (ui.addRuleBtn) ui.addRuleBtn.disabled = saving || draft.rules.length >= maxRules;

    if (ui.live) {
      ui.live.setMetric('leagues', String(draft.leagues.length), {
        tone: draft.enabled && draft.leagues.length === 0 ? 'warn' : '',
        sub: draft.leagues.length > 0 ? draft.leagues.join(', ') : d.leaguesEmpty,
      });
      ui.live.setMetric('rules', `${draft.rules.length} / ${maxRules}`, {
        tone: draft.enabled && activeReady ? 'ok' : '',
        sub: !draft.enabled ? d.liveDisabledSub : '',
      });
      ui.live.setMetric(
        'preview',
        previewResult
          ? d.livePreviewOk(previewResult.rewards?.length || 0, previewResult.left?.length || 0)
          : d.livePreviewNone,
        { tone: previewResult ? 'accent' : '' }
      );
    }
  }

  function paintLeagues() {
    const d = L();
    if (!ui.leagueChips) return;
    if (draft.leagues.length === 0) {
      const empty = document.createElement('span');
      empty.className = 'muted';
      empty.textContent = d.leaguesEmpty;
      ui.leagueChips.replaceChildren(empty);
    } else {
      const chips = draft.leagues.map((lg, idx) => {
        const chip = document.createElement('span');
        chip.className = 'bsu-chip';
        const txt = document.createElement('span');
        txt.textContent = lg;
        const rm = document.createElement('button');
        rm.type = 'button';
        rm.className = 'btn-sm';
        rm.textContent = '×';
        rm.disabled = saving;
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
    }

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
      td.className = 'muted';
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
      tools.className = 'bsu-inline-group';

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
      delBtn.className = 'btn-sm danger';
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
    head.className = 'bsu-inline-bar';
    const edTitle = document.createElement('h3');
    edTitle.className = 'bsu-group-title';
    edTitle.textContent = editor.index >= 0 ? d.editorEditTitle(editor.index) : d.editorNewTitle;
    const idGroup = document.createElement('label');
    idGroup.className = 'bsu-inline-group';
    const idLbl = document.createElement('span');
    idLbl.textContent = d.ruleIdLbl;
    const idIn = document.createElement('input');
    idIn.type = 'text';
    idIn.id = 'v1435RuleId';
    idIn.placeholder = d.ruleIdPh;
    idIn.maxLength = 32;
    idIn.value = editor.id;
    idIn.oninput = () => { editor.id = idIn.value.trim(); };
    idGroup.append(idLbl, idIn);
    head.append(edTitle, idGroup);

    // 3-column flow: Give -> Receive -> Remaining
    const flow = document.createElement('div');
    flow.className = 'bsu-recipe-flow';

    // Stage 1: Give
    const stGive = document.createElement('div');
    stGive.className = 'bsu-recipe-stage';
    const stGiveTitle = document.createElement('strong');
    stGiveTitle.textContent = '1. ' + d.main;
    const inputsWrap = document.createElement('div');
    inputsWrap.className = 'bsu-group-body';

    editor.inputs.forEach((inp, iIdx) => {
      const row = document.createElement('div');
      row.className = 'bsu-inline-group';
      const stackPill = document.createElement('span');
      stackPill.className = 'bsu-base-pill';
      stackPill.textContent = d.maxStackPill(maxStackOf(inp.base));

      const sel = makeBaseSelect(inp.base, val => {
        inp.base = val;
        stackPill.textContent = d.maxStackPill(maxStackOf(val));
      });
      const cnt = document.createElement('input');
      cnt.type = 'number';
      cnt.className = 'bsu-num-input';
      cnt.min = '1';
      cnt.max = String(meta?.maxInputCount || 100);
      cnt.step = '1';
      cnt.value = inp.count;
      cnt.setAttribute('aria-label', d.countLbl);
      cnt.oninput = () => { inp.count = cnt.value; };
      const rm = document.createElement('button');
      rm.type = 'button';
      rm.className = 'btn-sm';
      rm.textContent = '×';
      rm.setAttribute('aria-label', d.removeInput);
      rm.disabled = editor.inputs.length <= 1;
      rm.onclick = () => { editor.inputs.splice(iIdx, 1); paintEditor(); };
      row.append(sel, cnt, stackPill, rm);
      inputsWrap.append(row);
    });

    const addInpBtn = document.createElement('button');
    addInpBtn.type = 'button';
    addInpBtn.className = 'btn-sm';
    addInpBtn.textContent = '+ ' + d.addInput;
    addInpBtn.disabled = editor.inputs.length >= (meta?.maxInputs || 4);
    addInpBtn.onclick = () => {
      editor.inputs.push({ base: firstBaseId(), count: '1' });
      paintEditor();
    };
    stGive.append(stGiveTitle, inputsWrap, addInpBtn);

    // Stage 2: Receive (with max stack pill right next to output count)
    const stGet = document.createElement('div');
    stGet.className = 'bsu-recipe-stage';
    const stGetTitle = document.createElement('strong');
    stGetTitle.textContent = '2. ' + d.second;
    const outRow = document.createElement('div');
    outRow.className = 'bsu-inline-group';
    const outMaxPill = document.createElement('span');
    outMaxPill.className = 'bsu-base-pill';
    outMaxPill.textContent = d.maxOutPill(maxStackOf(editor.output.base));

    const outCnt = document.createElement('input');
    outCnt.type = 'number';
    outCnt.className = 'bsu-num-input';
    outCnt.min = '1';
    outCnt.max = String(maxStackOf(editor.output.base));
    outCnt.step = '1';
    outCnt.value = editor.output.count;
    outCnt.setAttribute('aria-label', d.countLbl);
    outCnt.oninput = () => { editor.output.count = outCnt.value; };

    const outSel = makeBaseSelect(editor.output.base, val => {
      editor.output.base = val;
      const ms = maxStackOf(val);
      outCnt.max = String(ms);
      outMaxPill.textContent = d.maxOutPill(ms);
    });
    outRow.append(outSel, outCnt, outMaxPill);
    stGet.append(stGetTitle, outRow);

    // Stage 3: Remaining
    const stRem = document.createElement('div');
    stRem.className = 'bsu-recipe-stage';
    const stRemTitle = document.createElement('strong');
    stRemTitle.textContent = '3. ' + d.more;
    const stRemNote = document.createElement('small');
    stRemNote.className = 'muted';
    stRemNote.textContent = d.remainingRuleNote;
    stRem.append(stRemTitle, stRemNote);

    flow.append(stGive, stGet, stRem);

    const errP = document.createElement('small');
    errP.className = 'bsu-param-err';
    errP.setAttribute('role', 'alert');
    errP.hidden = !editor.error;
    errP.textContent = editor.error;

    const actions = document.createElement('div');
    actions.className = 'bsu-inline-bar';
    const applyBtn = document.createElement('button');
    applyBtn.type = 'button';
    applyBtn.className = 'btn primary';
    applyBtn.id = 'v1435ApplyRuleBtn';
    applyBtn.textContent = d.applyRule;
    applyBtn.onclick = () => commitEditor();
    const cancelBtn = document.createElement('button');
    cancelBtn.type = 'button';
    cancelBtn.className = 'btn';
    cancelBtn.textContent = d.cancelRule;
    cancelBtn.onclick = () => { editor = null; paintEditor(); };
    actions.append(applyBtn, cancelBtn);

    ui.editorBox.replaceChildren(head, flow, errP, actions);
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
    if (!ui.previewBody) return;

    // 3-column built-in preview: Give -> Receive -> Remaining
    const flow = document.createElement('div');
    flow.className = 'bsu-recipe-flow';

    // Col 1: Give (sample offer with max stack pill beside each count)
    const colGive = document.createElement('div');
    colGive.className = 'bsu-recipe-stage';
    const colGiveTitle = document.createElement('strong');
    colGiveTitle.textContent = '1. ' + d.main;

    const offerRows = document.createElement('div');
    offerRows.className = 'bsu-group-body';
    previewOffer.forEach((st, idx) => {
      const row = document.createElement('div');
      row.className = 'bsu-inline-group';
      const stackPill = document.createElement('span');
      stackPill.className = 'bsu-base-pill';
      stackPill.textContent = d.maxStackPill(maxStackOf(st.base));

      const sel = makeBaseSelect(st.base, val => {
        st.base = val;
        stackPill.textContent = d.maxStackPill(maxStackOf(val));
      });
      const cnt = document.createElement('input');
      cnt.type = 'number';
      cnt.className = 'bsu-num-input';
      cnt.min = '1';
      cnt.max = '10000';
      cnt.step = '1';
      cnt.value = String(st.count);
      cnt.setAttribute('aria-label', d.countLbl);
      cnt.oninput = () => { st.count = cnt.value; };
      const rm = document.createElement('button');
      rm.type = 'button';
      rm.className = 'btn-sm';
      rm.textContent = '×';
      rm.setAttribute('aria-label', d.removeInput);
      rm.onclick = () => { previewOffer.splice(idx, 1); paintPreview(); };
      row.append(sel, cnt, stackPill, rm);
      offerRows.append(row);
    });

    const pTools = document.createElement('div');
    pTools.className = 'bsu-inline-group';
    const addStackBtn = document.createElement('button');
    addStackBtn.type = 'button';
    addStackBtn.className = 'btn-sm';
    addStackBtn.textContent = '+ ' + d.addInput;
    addStackBtn.onclick = () => { previewOffer.push({ base: firstBaseId(), count: '1' }); paintPreview(); };

    const runBtn = document.createElement('button');
    runBtn.type = 'button';
    runBtn.className = 'btn primary';
    runBtn.id = 'v1435RunPreviewBtn';
    runBtn.textContent = d.runPreview;
    runBtn.onclick = () => runPreview();
    pTools.append(addStackBtn, runBtn);

    colGive.append(colGiveTitle, offerRows, pTools);

    // Col 2: Receive (Rewards + Consumed)
    const colGet = document.createElement('div');
    colGet.className = 'bsu-recipe-stage';
    const colGetTitle = document.createElement('strong');
    colGetTitle.textContent = '2. ' + d.second;

    // Col 3: Remaining
    const colLeft = document.createElement('div');
    colLeft.className = 'bsu-recipe-stage';
    const colLeftTitle = document.createElement('strong');
    colLeftTitle.id = 'v1435More';
    colLeftTitle.textContent = '3. ' + d.more;

    const outWrap = document.createElement('div');
    outWrap.id = 'v1435PreviewOut';
    outWrap.className = 'bsu-group-body';

    if (previewResult) {
      const rewP = document.createElement('div');
      rewP.textContent = d.rewardsTitle + ': ' + (previewResult.rewards?.length ? previewResult.rewards.map(x => `${x.count}× ${x.name}`).join(', ') : d.noneText);
      const usedP = document.createElement('small');
      usedP.className = 'muted';
      usedP.textContent = d.usedTitle + ': ' + (previewResult.used?.length ? previewResult.used.map(x => `${x.count}× ${x.name}`).join(', ') : d.noneText);
      outWrap.append(rewP, usedP);

      const leftP = document.createElement('div');
      leftP.textContent = d.leftTitle + ': ' + (previewResult.left?.length ? previewResult.left.map(x => `${x.count}× ${x.name}`).join(', ') : d.noneText);
      colLeft.append(colLeftTitle, leftP);
    } else {
      const idleP = document.createElement('small');
      idleP.className = 'muted';
      idleP.textContent = d.previewIdle;
      outWrap.append(idleP);

      const remHint = document.createElement('small');
      remHint.className = 'muted';
      remHint.textContent = d.remainingRuleNote;
      colLeft.append(colLeftTitle, remHint);
    }
    colGet.append(colGetTitle, outWrap);

    flow.append(colGive, colGet, colLeft);

    const errP = document.createElement('small');
    errP.className = 'bsu-param-err';
    errP.setAttribute('role', 'alert');
    errP.hidden = !previewError;
    errP.textContent = previewError;

    ui.previewBody.replaceChildren(flow, errP);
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
      paintStatus();
      return;
    }
    previewResult = res.data;
    paintPreview();
    paintStatus();
  }

  function paint() {
    const d = L();
    if (!ui.root) return;
    if (ui.hdr) ui.hdr.localize({ title: d.title, desc: d.desc, enable: d.on });
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.live) {
      ui.live.localize({
        title: d.liveTitle,
        baseNote: d.liveBase,
        labels: {
          leagues: d.liveMetricLeagues,
          rules: d.liveMetricRules,
          preview: d.liveMetricPreview,
        },
      });
    }
    if (ui.scopeNotice) ui.scopeNotice.set(d.scopeNote, true, 'info');
    if (ui.errNotice) {
      ui.errNotice.set(d.errLoad, loadFailed, 'danger');
      if (ui.errNotice.actionBtn) ui.errNotice.actionBtn.textContent = d.retry;
    }
    if (ui.leaguesCard) ui.leaguesCard.setHeader(d.leaguesCardTitle, d.leaguesCardDesc);
    if (ui.rulesCard) ui.rulesCard.setHeader(d.rulesTitle, d.rulesDesc);
    if (ui.previewCard) ui.previewCard.setHeader(d.previewCardTitle, d.previewCardDesc);

    if (ui.leagueLbl) ui.leagueLbl.textContent = d.leaguesLbl;
    if (ui.leagueIn) ui.leagueIn.placeholder = d.leaguesPh;
    if (ui.addLeagueBtn) ui.addLeagueBtn.textContent = d.addLeague;
    if (ui.addRuleBtn) ui.addRuleBtn.textContent = d.addRule;
    if (ui.thOrder) ui.thOrder.textContent = d.thOrder;
    if (ui.thGive) ui.thGive.textContent = d.thGive;
    if (ui.thGet) ui.thGet.textContent = d.thGet;
    if (ui.thActions) ui.thActions.textContent = d.thActions;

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
    if (ui.hdr && !loaded) ui.hdr.setStatus(L().loading, '');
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

    const titleEl = root.querySelector('#v1435Title');
    root.classList.add('bsu-sheet');

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1435RefreshBtn';
    refreshBtn.onclick = () => loadData(true);

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1435',
      titleEl,
      titleId: 'v1435Title',
      statusId: 'v1435Status',
      onId: 'v1435On',
      extraActions: [refreshBtn],
      onToggle: checked => { draft.enabled = checked; notifyChanged(); },
      onSave: () => saveChanges(),
      onDiscard: () => discardDraft(),
    });

    const live = BSUI.createLiveSummary({
      id: 'v1435LiveSummary',
      cols: 3,
      items: [
        { key: 'leagues' },
        { key: 'rules' },
        { key: 'preview' },
      ],
    });

    const errNotice = BSUI.createNotice({
      id: 'v1435ErrBox',
      tone: 'danger',
      role: 'alert',
      hidden: true,
      retryId: 'v1435RetryBtn',
      onAction: () => loadData(true),
    });

    const scopeNotice = BSUI.createNotice({
      id: 'v1435ScopeNote',
      tone: 'info',
    });

    // Top 2-col grid: SSF Leagues + Exchange Rules
    const topGrid = BSUI.createGroupGrid();

    const leaguesCard = BSUI.createGroupCard({ id: 'v1435LeaguesCard' });
    const leagueTools = document.createElement('div');
    leagueTools.className = 'bsu-inline-bar';
    const leagueWrap = document.createElement('label');
    leagueWrap.className = 'bsu-inline-group';
    const leagueLbl = document.createElement('span');
    leagueLbl.setAttribute('for', 'v1435LeagueIn');
    const leagueIn = document.createElement('input');
    leagueIn.type = 'text';
    leagueIn.id = 'v1435LeagueIn';
    leagueIn.maxLength = 64;
    leagueIn.setAttribute('list', 'v1435LeagueList');
    const leagueSuggest = document.createElement('datalist');
    leagueSuggest.id = 'v1435LeagueList';
    leagueWrap.append(leagueLbl, leagueIn, leagueSuggest);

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
    leagueTools.append(leagueWrap, addLeagueBtn);

    const leagueChips = document.createElement('div');
    leagueChips.className = 'bsu-chip-list';
    leaguesCard.body.append(leagueTools, leagueChips);

    const rulesCard = BSUI.createGroupCard({ id: 'v1435RulesCard' });
    const rulesBar = document.createElement('div');
    rulesBar.className = 'bsu-inline-bar';
    const addRuleBtn = document.createElement('button');
    addRuleBtn.type = 'button';
    addRuleBtn.className = 'btn primary';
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
    rulesBar.append(addRuleBtn);

    const region = document.createElement('div');
    region.className = 'bsu-table-card';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');
    const table = document.createElement('table');
    table.className = 'bsu-table';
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
    rulesCard.body.append(rulesBar, region);

    topGrid.append(leaguesCard.el, rulesCard.el);

    // Inline 3-column rule editor (Give -> Receive -> Remaining)
    const editorBox = document.createElement('div');
    editorBox.className = 'bsu-group-card';
    editorBox.id = 'v1435Editor';
    editorBox.hidden = true;

    // Built-in non-saving 3-column preview card
    const previewCard = BSUI.createGroupCard({ id: 'v1435PreviewBox', fullWidth: true });
    const previewBody = document.createElement('div');
    previewBody.className = 'bsu-group-body';
    previewCard.body.append(previewBody);

    root.replaceChildren(hdr.el, live.el, errNotice.el, scopeNotice.el, topGrid, editorBox, previewCard.el);

    Object.assign(ui, {
      hdr, refreshBtn, live, errNotice, scopeNotice,
      leaguesCard, leagueLbl, leagueIn, leagueSuggest, addLeagueBtn, leagueChips,
      rulesCard, addRuleBtn, thOrder, thGive, thGet, thActions, rulesBody,
      editorBox, previewCard, previewBody,
    });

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
    discard: discardDraft,
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Recipes = v14Recipes;
