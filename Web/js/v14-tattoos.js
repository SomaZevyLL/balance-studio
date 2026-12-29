// Balance Studio V14-28 Restored tattoos (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_TATTOOS_I18N = {
  ru: {
    btn: 'Возвращённые татуировки',
    title: 'Возвращённые татуировки',
    desc: 'Выпадение отключённых и запретных татуировок на проверенных картах Атласа с явными условиями включения.',
    main: 'Лиги',
    mainDesc: 'Выберите до 16 активных лиг и минимальный уровень области Атласа.',
    second: 'Отключённые татуировки',
    secondDesc: 'Относительный вес (0…1) в валютном пуле убийств монстров. 0 исключает запись.',
    more: 'Запретные татуировки',
    on: 'Включить',
    refresh: 'Обновить условия',
    retry: 'Повторить',
    search: 'Поиск по названию…',
    areaSearch: 'Фильтр областей Атласа…',
    kindLabel: 'Группа',
    kindAll: 'Все группы',
    kindDisabled: 'Отключённые',
    kindForbidden: 'Запретные',
    changedOnly: 'Только изменённые',
    prev: 'Назад',
    next: 'Далее',
    noResults: 'Ничего не найдено',
    areasTitle: 'Проверенные области Атласа',
    areasDesc: 'Выпадение действует только в выбранных обычных областях без коллизий.',
    minLevelLbl: 'Мин. уровень области (1…100)',
    selectAllAreas: 'Выбрать все',
    clearAreas: 'Очистить',
    prereqTitle: 'Условия включения',
    prereqDesc: 'Для включения нужны активная лига, загруженный каталог и хотя бы одна область. Отключение разрешено всегда.',
    prereqLeagueTitle: 'Активная лига',
    prereqLeagueOk: n => `Обнаружено лиг с игроками: ${n}`,
    prereqLeagueNo: 'Нет активных игроков в лигах — включение заблокировано, отключение доступно',
    prereqCatalogTitle: 'Каталог татуировок',
    prereqCatalogOk: n => `Загружено позиций: ${n}`,
    prereqCatalogNo: 'Каталог татуировок пуст или не загружен',
    prereqAreasTitle: 'Проверенные области Атласа',
    prereqAreasOk: (sel, tot) => `Выбрано ${sel} из ${tot}`,
    prereqAreasWarn: tot => `Доступно областей: ${tot} — выберите хотя бы одну`,
    prereqAreasNo: 'Нет доступных проверенных областей Атласа',
    tagReady: 'Готово',
    tagNeeded: 'Нужно выбрать',
    tagBlocked: 'Не выполнено',
    weightNote: 'Вес от 0 до 1 (шаг 0.01) — относительный вес в валютном пуле убийств монстров, а не вероятность в процентах.',
    noLeaguesWarn: 'Нет активных игроков в лигах: включение временно недоступно, отключение разрешено.',
    noAreasWarn: 'Нет доступных проверенных областей Атласа.',
    catalogEmpty: 'Каталог татуировок пока не загружен.',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без весов',
    statusBlocked: 'Включение недоступно',
    availOk: 'Доступно',
    availNo: 'Недоступно',
    thName: 'Название',
    thKind: 'Группа',
    thAvail: 'Эффект',
    thWeight: 'Вес (0…1)',
    resultsRegion: 'Список татуировок',
    forbiddenRegion: 'Запретные татуировки Восхождения',
    resetFieldAria: lbl => `Сбросить вес к 0: ${lbl}`,
    selectedLeagues: n => `Выбрано лиг: ${n}`,
    selectedAreas: (sel, tot) => `Выбрано областей: ${sel} из ${tot}`,
    activeWeightsCount: n => `Активных весов: ${n}`,
    loading: 'Загрузка каталога татуировок…',
    errLoad: 'Не удалось загрузить настройки возвращённых татуировок.',
    errSave: 'Не удалось сохранить настройки возвращённых татуировок.',
    errConflict: 'Настройки изменились в другой вкладке или возникла коллизия областей. Обновите раздел и повторите.',
    errMinLevel: 'Укажите целое число от 1 до 100.',
    errWeight: 'Введите число от 0 до 1 с шагом 0.01 или оставьте пустым.',
    errNeedLeagues: 'При включении выберите хотя бы одну активную лигу (до 16).',
    errNeedAreas: 'При включении выберите хотя бы одну проверенную область Атласа.',
    errBlockedEnable: 'Включение недоступно без активных игроков в лигах. Вы можете отключить раздел.',
    toastSaved: 'Настройки возвращённых татуировок сохранены.',
    liveTitle: 'Живой итог фильтра дропа',
    liveBaseNote: 'Только убийства монстров на выбранных картах',
    colWeights: 'Активных весов',
    colScope: 'Лиги и области',
    colMinLvl: 'Мин. уровень',
    previewOff: 'Раздел выключен (0 записей)',
    previewZeroWeights: 'Веса не заданы (0 записей)',
    previewWarnMissing: 'Не выбраны лиги или области',
    previewActive: (l, a) => `Лиг: ${l} · областей: ${a}`,
    forbiddenHint: 'Заменяют заметный узел Восхождения случайным заметным узлом выбранного класса. Малые узлы отклоняются.',
  },
  en: {
    btn: 'Restored tattoos',
    title: 'Restored tattoos',
    desc: 'Drop restored disabled and forbidden tattoos in verified Atlas maps with clear activation checks.',
    main: 'Leagues',
    mainDesc: 'Select up to 16 active leagues and the minimum Atlas area level.',
    second: 'Disabled tattoos',
    secondDesc: 'Relative weight (0…1) in the monster-kill currency pool. Zero omits the entry.',
    more: 'Forbidden tattoos',
    on: 'Enable',
    refresh: 'Refresh checks',
    retry: 'Retry',
    search: 'Search by name…',
    areaSearch: 'Filter Atlas areas…',
    kindLabel: 'Group',
    kindAll: 'All groups',
    kindDisabled: 'Disabled',
    kindForbidden: 'Forbidden',
    changedOnly: 'Changed only',
    prev: 'Previous',
    next: 'Next',
    noResults: 'No results',
    areasTitle: 'Verified Atlas areas',
    areasDesc: 'Drops apply only inside selected collision-free ordinary Atlas areas.',
    minLevelLbl: 'Min area level (1…100)',
    selectAllAreas: 'Select all',
    clearAreas: 'Clear',
    prereqTitle: 'Activation requirements',
    prereqDesc: 'Enabling requires an active league, a loaded catalog, and at least one area. Disabling is always allowed.',
    prereqLeagueTitle: 'Active league',
    prereqLeagueOk: n => `Active leagues detected: ${n}`,
    prereqLeagueNo: 'No active players in any league — enabling is blocked, disabling remains allowed',
    prereqCatalogTitle: 'Tattoo catalog',
    prereqCatalogOk: n => `Catalog entries loaded: ${n}`,
    prereqCatalogNo: 'Tattoo catalog is empty or not loaded',
    prereqAreasTitle: 'Verified Atlas areas',
    prereqAreasOk: (sel, tot) => `Selected ${sel} of ${tot}`,
    prereqAreasWarn: tot => `${tot} areas available — select at least one`,
    prereqAreasNo: 'No verified Atlas areas available',
    tagReady: 'Ready',
    tagNeeded: 'Select',
    tagBlocked: 'Missing',
    weightNote: 'Weight from 0 to 1 (step 0.01) is a relative weight in the monster-kill currency pool, not a probability percentage.',
    noLeaguesWarn: 'No active players in any league: enabling is unavailable, turning off is allowed.',
    noAreasWarn: 'No verified Atlas areas are available.',
    catalogEmpty: 'Tattoo catalog is not loaded yet.',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no weights',
    statusBlocked: 'Enabling unavailable',
    availOk: 'Available',
    availNo: 'Unavailable',
    thName: 'Name',
    thKind: 'Group',
    thAvail: 'Effect',
    thWeight: 'Weight (0…1)',
    resultsRegion: 'Tattoos list',
    forbiddenRegion: 'Forbidden Ascendancy tattoos',
    resetFieldAria: lbl => `Reset weight to 0: ${lbl}`,
    selectedLeagues: n => `Selected leagues: ${n}`,
    selectedAreas: (sel, tot) => `Selected areas: ${sel} of ${tot}`,
    activeWeightsCount: n => `Active weights: ${n}`,
    loading: 'Loading restored tattoos catalog…',
    errLoad: 'Could not load restored tattoos settings.',
    errSave: 'Could not save restored tattoos settings.',
    errConflict: 'Settings changed elsewhere or an area filter collision was detected. Refresh and retry.',
    errMinLevel: 'Enter a whole number from 1 to 100.',
    errWeight: 'Enter a number from 0 to 1 in 0.01 steps, or leave blank.',
    errNeedLeagues: 'Select at least one active league (up to 16) when enabled.',
    errNeedAreas: 'Select at least one verified Atlas area when enabled.',
    errBlockedEnable: 'Enabling is unavailable without active players in a league. You can still turn this section off.',
    toastSaved: 'Restored tattoos settings saved.',
    liveTitle: 'Live drop filter summary',
    liveBaseNote: 'Monster kills in selected Atlas maps only',
    colWeights: 'Active weights',
    colScope: 'Leagues and areas',
    colMinLvl: 'Min level',
    previewOff: 'Disabled (0 entries)',
    previewZeroWeights: 'No weights set (0 entries)',
    previewWarnMissing: 'Leagues or areas not selected',
    previewActive: (l, a) => `Leagues: ${l} · areas: ${a}`,
    forbiddenHint: 'Replaces an Ascendancy notable with a random notable from the matching class pool. Small nodes are rejected.',
  }
};

const v14Tattoos = (() => {
  const VIEW_KEY = 'v1428';
  const SLUG = 'tattoos';
  const PAGE_SIZE = 12;

  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let mounted = false;
  let active = false;
  let loaded = false;
  let loading = false;
  let saving = false;
  let loadFailed = false;
  let navRegistered = false;
  let activeSignal = undefined;

  let searchQuery = '';
  let areaQuery = '';
  let kindFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;

  let metaRows = [];
  let metaLeagues = [];
  let metaAreas = [];
  let canEnable = false;
  let blockedReasonRu = '';
  let blockedReasonEn = '';

  function makeDefaultFlat() {
    return { enabled: false, minLevel: '68', leagues: '', areaIds: '' };
  }

  let savedFlat = makeDefaultFlat();
  let draftFlat = makeDefaultFlat();
  let fieldErrors = {};
  let formError = '';

  const ui = {};
  const weightInputsById = new Map();
  const forbiddenInputsById = new Map();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function L() { return V14_TATTOOS_I18N[curLang()] || V14_TATTOOS_I18N.ru; }

  function notify(msg, tone) {
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function parseListStr(str) {
    if (!str) return [];
    return String(str).split('\n').map(s => s.trim()).filter(Boolean).sort();
  }

  function formatListStr(arr) {
    if (!Array.isArray(arr) || !arr.length) return '';
    return [...new Set(arr.map(s => String(s || '').trim()).filter(Boolean))].sort().join('\n');
  }

  function weightKey(id) { return 'w:' + id; }

  function formatWeightVal(num) {
    const n = Number(num);
    if (!Number.isFinite(n) || n <= 0) return '';
    const clamped = Math.min(1, Math.max(0, Math.round(n * 100) / 100));
    return clamped <= 0 ? '' : String(Number(clamped.toFixed(2)));
  }

  function configToFlat(cfg, rows) {
    const flat = makeDefaultFlat();
    const src = cfg && typeof cfg === 'object' ? cfg : {};
    flat.enabled = Boolean(src.enabled);
    const lvl = Number(src.minLevel);
    flat.minLevel = Number.isInteger(lvl) && lvl >= 1 && lvl <= 100 ? String(lvl) : '68';
    flat.leagues = formatListStr(src.leagues);
    flat.areaIds = formatListStr(src.areaIds);
    const wMap = src.weights && typeof src.weights === 'object' ? src.weights : {};
    const ids = new Set();
    for (const r of rows || []) if (r && r.id) ids.add(r.id);
    for (const k of Object.keys(wMap)) ids.add(k);
    for (const id of ids) flat[weightKey(id)] = formatWeightVal(wMap[id]);
    return flat;
  }

  function flatToConfig(flat) {
    const weights = {};
    for (const [k, raw] of Object.entries(flat)) {
      if (!k.startsWith('w:')) continue;
      const s = String(raw ?? '').trim();
      if (s === '') continue;
      const n = Number(s);
      if (Number.isFinite(n) && n > 0) {
        const rounded = Math.min(1, Math.max(0, Math.round(n * 100) / 100));
        if (rounded > 0) weights[k.slice(2)] = Number(rounded.toFixed(2));
      }
    }
    const lvl = Number(String(flat.minLevel ?? '').trim());
    return {
      enabled: Boolean(flat.enabled),
      leagues: parseListStr(flat.leagues),
      areaIds: parseListStr(flat.areaIds),
      minLevel: Number.isInteger(lvl) ? lvl : 68,
      weights,
    };
  }

  function activeWeightCount(flat) {
    let n = 0;
    for (const [k, raw] of Object.entries(flat)) {
      if (!k.startsWith('w:')) continue;
      const num = Number(String(raw ?? '').trim());
      if (Number.isFinite(num) && num > 0) n++;
    }
    return n;
  }

  function hasDraftChanges() {
    const keys = new Set([...Object.keys(savedFlat), ...Object.keys(draftFlat)]);
    for (const k of keys) {
      if ((savedFlat[k] ?? '') !== (draftFlat[k] ?? '')) return true;
    }
    return false;
  }

  function syncNav() {
    if (ui.header) {
      ui.header.setDirtyState({ dirty: hasDraftChanges(), valid: Object.keys(fieldErrors).length === 0, saving });
    }
    if (typeof studioNav === 'undefined') return;
    if (typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
  }

  function ensureNavRegistered() {
    if (navRegistered || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navRegistered = true;
    studioNav.register(VIEW_KEY, {
      async save() { await saveNow(); },
      async discard() { discardDraft(); },
    });
  }

  function setBaselineFromSaved() {
    if (typeof studioNav === 'undefined' || typeof studioNav.baseline !== 'function') return;
    studioNav.baseline(VIEW_KEY, () => ({ ...draftFlat }));
  }

  function validateWeightRaw(raw) {
    const s = String(raw ?? '').trim();
    if (s === '') return { ok: true, value: 0 };
    if (!/^\d+(?:\.\d{1,4})?$/.test(s)) return { ok: false, message: L().errWeight };
    const n = Number(s);
    if (!Number.isFinite(n) || n < 0 || n > 1) return { ok: false, message: L().errWeight };
    if (Math.abs(n * 100 - Math.round(n * 100)) > 1e-6) return { ok: false, message: L().errWeight };
    return { ok: true, value: Number((Math.round(n * 100) / 100).toFixed(2)) };
  }

  function validateMinLevelRaw(raw) {
    const s = String(raw ?? '').trim();
    if (!/^\d+$/.test(s)) return { ok: false, message: L().errMinLevel };
    const n = Number(s);
    if (!Number.isInteger(n) || n < 1 || n > 100) return { ok: false, message: L().errMinLevel };
    return { ok: true, value: n };
  }

  function validateAllForSave() {
    fieldErrors = {};
    formError = '';

    const lvlCheck = validateMinLevelRaw(draftFlat.minLevel);
    if (!lvlCheck.ok) fieldErrors.minLevel = lvlCheck.message;

    for (const r of metaRows) {
      const k = weightKey(r.id);
      const res = validateWeightRaw(draftFlat[k] ?? '');
      if (!res.ok) fieldErrors[k] = res.message;
    }

    // Always allow turning off cleanly even when league context is lost;
    // require active league + areas only when enabling.
    if (draftFlat.enabled) {
      if (!canEnable && metaLeagues.length === 0) formError = L().errBlockedEnable;
      else if (parseListStr(draftFlat.leagues).length === 0) formError = L().errNeedLeagues;
      else if (parseListStr(draftFlat.areaIds).length === 0) formError = L().errNeedAreas;
    }

    paintErrors();
    return Object.keys(fieldErrors).length === 0 && !formError;
  }

  function paintErrors() {
    if (ui.minLevelInput && ui.minLevelErr) {
      const err = fieldErrors.minLevel || '';
      ui.minLevelErr.textContent = err;
      ui.minLevelErr.hidden = !err;
      if (err) ui.minLevelInput.setAttribute('aria-invalid', 'true');
      else ui.minLevelInput.removeAttribute('aria-invalid');
    }
    if (ui.formErr) {
      ui.formErr.set(formError, Boolean(formError), 'danger');
    }
    for (const [id, ref] of [...weightInputsById.entries(), ...forbiddenInputsById.entries()]) {
      const err = fieldErrors[weightKey(id)] || '';
      if (ref.errEl) { ref.errEl.textContent = err; ref.errEl.hidden = !err; }
      if (ref.input) {
        if (err) ref.input.setAttribute('aria-invalid', 'true');
        else ref.input.removeAttribute('aria-invalid');
      }
    }
  }

  function paintPrerequisites() {
    if (!ui.prereqList) return;
    const d = L();
    const lSel = parseListStr(draftFlat.leagues).length;
    const aSel = parseListStr(draftFlat.areaIds).length;
    ui.prereqList.replaceChildren();

    const addItem = (titleTxt, detailTxt, tone, tagTxt) => {
      const it = BSUI.el('div', 'bsu-check-item' + (tone ? ' is-' + tone : ''));
      const main = BSUI.el('div', 'bsu-check-main');
      main.append(BSUI.el('span', 'bsu-check-title', titleTxt), BSUI.el('span', 'bsu-check-detail', detailTxt));
      it.append(main, BSUI.el('span', 'badge' + (tone === 'ok' ? ' ok' : tone === 'danger' ? ' danger' : tone === 'warn' ? ' warn' : ''), tagTxt));
      ui.prereqList.append(it);
    };

    if (metaLeagues.length > 0) {
      addItem(d.prereqLeagueTitle, d.prereqLeagueOk(metaLeagues.length), lSel > 0 ? 'ok' : 'warn', lSel > 0 ? d.tagReady : d.tagNeeded);
    } else {
      addItem(d.prereqLeagueTitle, d.prereqLeagueNo, 'danger', d.tagBlocked);
    }

    if (metaRows.length > 0) {
      addItem(d.prereqCatalogTitle, d.prereqCatalogOk(metaRows.length), 'ok', d.tagReady);
    } else {
      addItem(d.prereqCatalogTitle, d.prereqCatalogNo, 'danger', d.tagBlocked);
    }

    if (metaAreas.length === 0) {
      addItem(d.prereqAreasTitle, d.prereqAreasNo, 'danger', d.tagBlocked);
    } else if (aSel > 0) {
      addItem(d.prereqAreasTitle, d.prereqAreasOk(aSel, metaAreas.length), 'ok', d.tagReady);
    } else {
      addItem(d.prereqAreasTitle, d.prereqAreasWarn(metaAreas.length), 'warn', d.tagNeeded);
    }
  }

  function paintStatusAndPreview() {
    const d = L();
    const wCount = activeWeightCount(draftFlat);
    const lCount = parseListStr(draftFlat.leagues).length;
    const aCount = parseListStr(draftFlat.areaIds).length;
    const lvl = Number(draftFlat.minLevel) || 68;

    if (ui.header) {
      if (!canEnable && !draftFlat.enabled && metaLeagues.length === 0) {
        ui.header.setStatus(d.statusBlocked, 'danger');
      } else if (!draftFlat.enabled) {
        ui.header.setStatus(d.statusOff, '');
      } else if (wCount > 0 && lCount > 0 && aCount > 0) {
        ui.header.setStatus(d.statusOn, 'ok');
      } else {
        ui.header.setStatus(d.statusIdle, 'warn');
      }
      if (ui.header.scopeBadges[0]) ui.header.scopeBadges[0].textContent = d.activeWeightsCount(wCount);
      ui.header.setDirtyState({ dirty: hasDraftChanges(), valid: Object.keys(fieldErrors).length === 0, saving });
    }

    if (ui.leaguesCount) ui.leaguesCount.textContent = d.selectedLeagues(lCount);
    if (ui.areasCount) ui.areasCount.textContent = d.selectedAreas(aCount, metaAreas.length);

    if (ui.blockedBanner) {
      const reason = curLang() === 'en' ? blockedReasonEn : blockedReasonRu;
      const showWarn = !canEnable && !!reason;
      ui.blockedBanner.set(showWarn ? reason : '', showWarn, 'warn');
    }

    if (ui.live) {
      ui.live.setMetric('weights', String(wCount), {
        tone: draftFlat.enabled && wCount > 0 ? 'ok' : '',
        sub: !draftFlat.enabled ? d.previewOff : (wCount === 0 ? d.previewZeroWeights : ''),
      });
      ui.live.setMetric('scope', lCount > 0 && aCount > 0 ? d.previewActive(lCount, aCount) : d.previewWarnMissing, {
        tone: (lCount > 0 && aCount > 0) ? 'accent' : (draftFlat.enabled ? 'warn' : ''),
      });
      ui.live.setMetric('minlvl', `${lvl}+`, { tone: lvl !== 68 ? 'accent' : '' });
    }

    paintPrerequisites();
  }

  function paintLeagues() {
    if (!ui.leaguesList) return;
    const d = L();
    const selected = new Set(parseListStr(draftFlat.leagues));
    const displayLeagues = [...new Set([...metaLeagues, ...selected])].sort();
    ui.leaguesList.replaceChildren();

    if (displayLeagues.length === 0) {
      ui.leaguesList.append(BSUI.el('small', 'muted', d.noLeaguesWarn));
      return;
    }

    for (const lg of displayLeagues) {
      const lbl = BSUI.el('label', 'bsu-chip is-clickable' + (selected.has(lg) ? ' is-active' : ''));
      const cb = document.createElement('input');
      cb.type = 'checkbox';
      cb.checked = selected.has(lg);
      cb.disabled = saving || !loaded;
      cb.onchange = () => {
        const next = new Set(parseListStr(draftFlat.leagues));
        if (cb.checked) {
          if (next.size >= 16) { cb.checked = false; return; }
          next.add(lg);
        } else {
          next.delete(lg);
        }
        draftFlat.leagues = formatListStr([...next]);
        lbl.classList.toggle('is-active', cb.checked);
        formError = '';
        paintErrors();
        paintStatusAndPreview();
        syncNav();
      };
      lbl.append(cb, document.createTextNode(' ' + lg));
      ui.leaguesList.append(lbl);
    }
  }

  function paintAreas() {
    if (!ui.areasList) return;
    const d = L();
    const selected = new Set(parseListStr(draftFlat.areaIds));
    const q = areaQuery.trim().toLowerCase();
    ui.areasList.replaceChildren();

    const filtered = metaAreas.filter(a => {
      if (!q) return true;
      return String(a.name || '').toLowerCase().includes(q) || String(a.id || '').toLowerCase().includes(q);
    });

    if (metaAreas.length === 0) { ui.areasList.append(BSUI.el('small', 'muted', d.noAreasWarn)); return; }
    if (filtered.length === 0) { ui.areasList.append(BSUI.el('small', 'muted', d.noResults)); return; }

    for (const area of filtered) {
      const lbl = BSUI.el('label', 'bsu-chip is-clickable' + (selected.has(area.id) ? ' is-active' : ''));
      const cb = document.createElement('input');
      cb.type = 'checkbox';
      cb.checked = selected.has(area.id);
      cb.disabled = saving || !loaded;
      cb.onchange = () => {
        const next = new Set(parseListStr(draftFlat.areaIds));
        if (cb.checked) next.add(area.id);
        else next.delete(area.id);
        draftFlat.areaIds = formatListStr([...next]);
        lbl.classList.toggle('is-active', cb.checked);
        formError = '';
        paintErrors();
        paintStatusAndPreview();
        syncNav();
      };
      lbl.append(cb, document.createTextNode(' ' + area.name));
      ui.areasList.append(lbl);
    }
  }

  function displayRowTitle(row) {
    if (row.kind === 'forbidden') {
      const cls = curLang() === 'en' ? row.classEn : row.classRu;
      return cls ? `${row.name} (${cls})` : row.name;
    }
    return row.name;
  }

  function createWeightEditorCell(row, prefix, targetMap) {
    const d = L();
    const k = weightKey(row.id);
    const wrap = BSUI.el('div', 'bsu-inline-group');

    const input = document.createElement('input');
    input.type = 'number';
    input.className = 'input-sm';
    input.id = `${prefix}_${row.id.replace(/[^a-zA-Z0-9_-]/g, '_')}`;
    input.min = '0'; input.max = '1'; input.step = '0.01'; input.placeholder = '0';
    input.setAttribute('aria-label', `${displayRowTitle(row)} — ${d.thWeight}`);
    input.value = draftFlat[k] ?? '';
    input.disabled = saving || !loaded || !row.available;

    const errEl = BSUI.el('div', 'bsu-param-err');
    errEl.id = input.id + '_err';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    const resetBtn = BSUI.el('button', 'bsu-reset-btn' + ((draftFlat[k] ?? '') ? ' is-active' : ''), '↺');
    resetBtn.type = 'button';
    resetBtn.setAttribute('aria-label', d.resetFieldAria(displayRowTitle(row)));
    resetBtn.disabled = saving || !loaded || !row.available || !(draftFlat[k] ?? '');

    const syncPeerInput = val => {
      for (const peer of [weightInputsById.get(row.id), forbiddenInputsById.get(row.id)]) {
        if (!peer) continue;
        if (peer.input && peer.input !== input) peer.input.value = val;
        if (peer.resetBtn) {
          const has = Boolean(String(val || '').trim());
          peer.resetBtn.disabled = saving || !loaded || !row.available || !has;
          peer.resetBtn.classList.toggle('is-active', has);
        }
      }
    };

    input.oninput = () => {
      const val = String(input.value ?? '').trim();
      draftFlat[k] = val;
      const checkRes = validateWeightRaw(val);
      if (checkRes.ok) delete fieldErrors[k];
      else fieldErrors[k] = checkRes.message;
      syncPeerInput(val);
      paintErrors();
      paintStatusAndPreview();
      syncNav();
    };

    resetBtn.onclick = () => {
      draftFlat[k] = '';
      input.value = '';
      delete fieldErrors[k];
      syncPeerInput('');
      paintErrors();
      paintStatusAndPreview();
      syncNav();
    };

    wrap.append(input, resetBtn);
    targetMap.set(row.id, { input, resetBtn, errEl });
    return { wrap, errEl };
  }

  function getFilteredRows() {
    const q = searchQuery.trim().toLowerCase();
    return metaRows.filter(row => {
      if (kindFilter !== 'all' && row.kind !== kindFilter) return false;
      if (changedOnly) {
        const k = weightKey(row.id);
        if (String(draftFlat[k] ?? '').trim() === '' && String(savedFlat[k] ?? '').trim() === '') return false;
      }
      if (!q) return true;
      const hay = `${row.name || ''} ${row.classRu || ''} ${row.classEn || ''} ${row.kind || ''}`.toLowerCase();
      return hay.includes(q);
    });
  }

  function paintTable() {
    if (!ui.tbody) return;
    const d = L();
    weightInputsById.clear();
    ui.tbody.replaceChildren();

    const filtered = getFilteredRows();
    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    tablePage = Math.min(Math.max(1, tablePage), totalPages);
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'muted';
      td.textContent = metaRows.length === 0 ? d.catalogEmpty : d.noResults;
      tr.append(td);
      ui.tbody.append(tr);
    } else {
      for (const row of slice) {
        const tr = document.createElement('tr');
        const tdName = document.createElement('td'); tdName.textContent = displayRowTitle(row);
        const tdKind = document.createElement('td'); tdKind.textContent = row.kind === 'forbidden' ? d.kindForbidden : d.kindDisabled;
        const tdAvail = document.createElement('td');
        tdAvail.append(BSUI.el('span', 'badge' + (row.available ? ' ok' : ' danger'), row.available ? d.availOk : (row.reason ? `${d.availNo}: ${row.reason}` : d.availNo)));
        const tdWeight = document.createElement('td');
        const { wrap, errEl } = createWeightEditorCell(row, 'v1428w', weightInputsById);
        tdWeight.append(wrap, errEl);
        tr.append(tdName, tdKind, tdAvail, tdWeight);
        ui.tbody.append(tr);
      }
    }

    if (ui.pager) ui.pager.update(tablePage, totalPages, loading || saving);
    paintErrors();
  }

  function paintForbiddenList() {
    if (!ui.forbiddenTbody) return;
    const d = L();
    forbiddenInputsById.clear();
    ui.forbiddenTbody.replaceChildren();
    const forbiddenRows = metaRows.filter(r => r.kind === 'forbidden');
    if (forbiddenRows.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 3; td.className = 'muted'; td.textContent = d.catalogEmpty;
      tr.append(td); ui.forbiddenTbody.append(tr);
      return;
    }
    for (const row of forbiddenRows) {
      const tr = document.createElement('tr');
      const tdName = document.createElement('td'); tdName.textContent = displayRowTitle(row);
      const tdAvail = document.createElement('td');
      tdAvail.append(BSUI.el('span', 'badge' + (row.available ? ' ok' : ' danger'), row.available ? d.availOk : (row.reason ? `${d.availNo}: ${row.reason}` : d.availNo)));
      const tdWeight = document.createElement('td');
      const { wrap, errEl } = createWeightEditorCell(row, 'v1428f', forbiddenInputsById);
      tdWeight.append(wrap, errEl);
      tr.append(tdName, tdAvail, tdWeight);
      ui.forbiddenTbody.append(tr);
    }
    paintErrors();
  }

  function paintAll() {
    if (!mounted) return;
    if (ui.header && ui.header.onInput) {
      ui.header.onInput.checked = Boolean(draftFlat.enabled);
      // Always allow unchecking (turning off) when currently enabled, even if league context was lost!
      ui.header.onInput.disabled = saving || !loaded;
    }
    if (ui.minLevelInput) {
      ui.minLevelInput.value = draftFlat.minLevel ?? '68';
      ui.minLevelInput.disabled = saving || !loaded;
    }
    if (ui.selectAllAreasBtn) ui.selectAllAreasBtn.disabled = saving || !loaded || metaAreas.length === 0;
    if (ui.clearAreasBtn) ui.clearAreasBtn.disabled = saving || !loaded;
    paintLeagues();
    paintAreas();
    paintTable();
    paintForbiddenList();
    paintStatusAndPreview();
    paintErrors();
  }

  function applyTexts() {
    if (!mounted) return;
    const d = L();
    ui.header.localize({ title: d.title, desc: d.desc, enable: d.on });
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.prereqRefreshBtn) ui.prereqRefreshBtn.textContent = d.refresh;
    ui.live.localize({
      title: d.liveTitle,
      baseNote: d.liveBaseNote,
      labels: { weights: d.colWeights, scope: d.colScope, minlvl: d.colMinLvl },
    });
    ui.prereqCard.setHeader(d.prereqTitle, d.prereqDesc);
    ui.leaguesCard.setHeader(d.main, d.mainDesc);
    ui.areasCard.setHeader(d.areasTitle, d.areasDesc);
    ui.tableCardTitle.textContent = d.second;
    ui.weightNote.textContent = d.weightNote;
    ui.minLevelLbl.textContent = d.minLevelLbl;
    ui.areaSearchInput.placeholder = d.areaSearch;
    ui.areaSearchInput.setAttribute('aria-label', d.areaSearch);
    ui.selectAllAreasBtn.textContent = d.selectAllAreas;
    ui.clearAreasBtn.textContent = d.clearAreas;
    ui.searchInput.placeholder = d.search;
    ui.searchInput.setAttribute('aria-label', d.search);
    ui.kindSel.setAttribute('aria-label', d.kindLabel);
    ui.optAll.textContent = d.kindAll;
    ui.optDisabled.textContent = d.kindDisabled;
    ui.optForbidden.textContent = d.kindForbidden;
    ui.changedOnlyText.textContent = ' ' + d.changedOnly;
    ui.tableRegion.setAttribute('aria-label', d.resultsRegion);
    ui.thName.textContent = d.thName;
    ui.thKind.textContent = d.thKind;
    ui.thAvail.textContent = d.thAvail;
    ui.thWeight.textContent = d.thWeight;
    ui.pager.localize({ prev: d.prev, next: d.next });
    ui.moreSummary.textContent = d.more;
    ui.forbiddenHint.textContent = d.forbiddenHint;
    ui.forbiddenRegion.setAttribute('aria-label', d.forbiddenRegion);
    ui.fThName.textContent = d.thName;
    ui.fThAvail.textContent = d.thAvail;
    ui.fThWeight.textContent = d.thWeight;
    ui.loadingNotice.set(d.loading, loading);
    ui.errNotice.set(d.errLoad, loadFailed);
    if (ui.errNotice.actionBtn) ui.errNotice.actionBtn.textContent = d.retry;
    paintAll();
  }

  function mount(root) {
    if (!root) return;
    if (mounted) return;
    mounted = true;

    let titleEl = root.querySelector('#v1428Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1428Title';
      titleEl.setAttribute('tabindex', '-1');
    }

    const sheet = BSUI.el('div', 'bsu-sheet');

    const refreshBtn = BSUI.el('button', 'btn-sm');
    refreshBtn.type = 'button';
    refreshBtn.id = 'v1428RefreshBtn';
    refreshBtn.onclick = () => loadData(true);
    ui.refreshBtn = refreshBtn;

    const header = BSUI.createEditorHeader({
      prefix: 'v1428',
      titleEl,
      titleId: 'v1428Title',
      statusId: 'v1428Status',
      onId: 'v1428On',
      badges: [{ id: 'v1428WeightCount', className: 'bsu-scope-badge' }],
      showSaveActions: true,
      extraActions: [refreshBtn],
      onToggle: checked => {
        draftFlat.enabled = checked;
        formError = '';
        paintErrors();
        paintStatusAndPreview();
        syncNav();
      },
      onSave: () => saveNow(),
      onDiscard: () => discardDraft(),
    });
    ui.header = header;

    const loadingNotice = BSUI.createNotice({ id: 'v1428Loading', tone: 'info', hidden: true });
    const errNotice = BSUI.createNotice({
      id: 'v1428LoadErr',
      tone: 'danger',
      role: 'alert',
      hidden: true,
      retryId: 'v1428RetryBtn',
      onAction: () => loadData(true),
    });
    const blockedBanner = BSUI.createNotice({ id: 'v1428BlockedBanner', tone: 'warn', role: 'status', hidden: true });
    const formErr = BSUI.createNotice({ id: 'v1428FormErr', tone: 'danger', role: 'alert', hidden: true });
    ui.loadingNotice = loadingNotice;
    ui.errNotice = errNotice;
    ui.blockedBanner = blockedBanner;
    ui.formErr = formErr;

    const live = BSUI.createLiveSummary({
      id: 'v1428PreviewBox',
      cols: 3,
      items: [
        { key: 'weights', valueId: 'v1428PreviewText' },
        { key: 'scope' },
        { key: 'minlvl' },
      ],
    });
    ui.live = live;

    const topGrid = BSUI.createGroupGrid();

    // Prerequisites checklist card with inline Refresh button
    const prereqCard = BSUI.createGroupCard({ id: 'v1428PrereqCard', fullWidth: true });
    const prereqRefreshBtn = BSUI.el('button', 'btn-sm');
    prereqRefreshBtn.type = 'button';
    prereqRefreshBtn.id = 'v1428PrereqRefresh';
    prereqRefreshBtn.onclick = () => loadData(true);
    prereqCard.head.append(prereqRefreshBtn);
    const prereqList = BSUI.el('div', 'bsu-checklist');
    prereqList.id = 'v1428PrereqList';
    prereqCard.body.append(prereqList);
    ui.prereqCard = prereqCard;
    ui.prereqRefreshBtn = prereqRefreshBtn;
    ui.prereqList = prereqList;

    // Leagues + Min Level card
    const leaguesCard = BSUI.createGroupCard({ id: 'v1428LeaguesCard', titleId: 'v1428Main' });
    const leaguesCount = BSUI.el('small', 'bsu-field-meta');
    leaguesCount.id = 'v1428LeaguesCount';
    const leaguesList = BSUI.el('div', 'bsu-chip-list');
    leaguesList.id = 'v1428LeaguesList';

    const lvlField = BSUI.el('div', 'bsu-field');
    const minLevelLbl = document.createElement('label');
    minLevelLbl.setAttribute('for', 'v1428MinLevel');
    const minLevelInput = document.createElement('input');
    minLevelInput.type = 'number'; minLevelInput.id = 'v1428MinLevel';
    minLevelInput.min = '1'; minLevelInput.max = '100'; minLevelInput.step = '1'; minLevelInput.value = '68';
    minLevelInput.oninput = () => {
      draftFlat.minLevel = String(minLevelInput.value ?? '').trim();
      const checkRes = validateMinLevelRaw(draftFlat.minLevel);
      if (checkRes.ok) delete fieldErrors.minLevel;
      else fieldErrors.minLevel = checkRes.message;
      paintErrors();
      paintStatusAndPreview();
      syncNav();
    };
    const minLevelErr = BSUI.el('small', 'bsu-param-err');
    minLevelErr.id = 'v1428MinLevelErr';
    minLevelErr.setAttribute('role', 'alert');
    minLevelErr.hidden = true;
    lvlField.append(minLevelLbl, minLevelInput, minLevelErr);
    leaguesCard.body.append(leaguesCount, leaguesList, lvlField);
    ui.leaguesCard = leaguesCard;
    ui.leaguesCount = leaguesCount;
    ui.leaguesList = leaguesList;
    ui.minLevelLbl = minLevelLbl;
    ui.minLevelInput = minLevelInput;
    ui.minLevelErr = minLevelErr;

    // Verified Atlas areas card
    const areasCard = BSUI.createGroupCard({ id: 'v1428AreasCard', titleId: 'v1428AreasTitle' });
    const areasCount = BSUI.el('small', 'bsu-field-meta');
    areasCount.id = 'v1428AreasCount';
    const areaBar = BSUI.el('div', 'bsu-filter-bar');
    const areaSearchInput = document.createElement('input');
    areaSearchInput.type = 'search'; areaSearchInput.id = 'v1428AreaQuery'; areaSearchInput.maxLength = 80;
    areaSearchInput.oninput = () => { areaQuery = String(areaSearchInput.value || ''); paintAreas(); };
    const selectAllAreasBtn = BSUI.el('button', 'btn-sm');
    selectAllAreasBtn.type = 'button'; selectAllAreasBtn.id = 'v1428SelectAllAreas';
    selectAllAreasBtn.onclick = () => {
      draftFlat.areaIds = formatListStr(metaAreas.map(a => a.id));
      formError = '';
      paintAreas(); paintErrors(); paintStatusAndPreview(); syncNav();
    };
    const clearAreasBtn = BSUI.el('button', 'btn-sm');
    clearAreasBtn.type = 'button'; clearAreasBtn.id = 'v1428ClearAreas';
    clearAreasBtn.onclick = () => {
      draftFlat.areaIds = '';
      paintAreas(); paintStatusAndPreview(); syncNav();
    };
    areaBar.append(areaSearchInput, selectAllAreasBtn, clearAreasBtn);
    const areasRegion = BSUI.el('div', 'bsu-node-list');
    areasRegion.setAttribute('role', 'region');
    areasRegion.tabIndex = 0;
    const areasList = BSUI.el('div', 'bsu-chip-list');
    areasList.id = 'v1428AreasList';
    areasRegion.append(areasList);
    areasCard.body.append(areasCount, areaBar, areasRegion);
    ui.areasCard = areasCard;
    ui.areasCount = areasCount;
    ui.areaSearchInput = areaSearchInput;
    ui.selectAllAreasBtn = selectAllAreasBtn;
    ui.clearAreasBtn = clearAreasBtn;
    ui.areasList = areasList;

    topGrid.append(prereqCard.el, leaguesCard.el, areasCard.el);

    // Tattoos catalog table card
    const tableCard = BSUI.el('div', 'bsu-table-card');
    const tableCardTitle = BSUI.el('h3', 'bsu-group-title');
    tableCardTitle.id = 'v1428Second';
    const weightNote = BSUI.el('p', 'bsu-group-desc');
    weightNote.id = 'v1428WeightNote';

    const filterBar = BSUI.el('div', 'bsu-filter-bar');
    const searchInput = document.createElement('input');
    searchInput.type = 'search'; searchInput.id = 'v1428Query'; searchInput.maxLength = 80;
    searchInput.oninput = () => { searchQuery = String(searchInput.value || ''); tablePage = 1; paintTable(); };

    const kindSel = document.createElement('select');
    kindSel.id = 'v1428KindSel';
    const optAll = document.createElement('option'); optAll.value = 'all';
    const optDisabled = document.createElement('option'); optDisabled.value = 'disabled';
    const optForbidden = document.createElement('option'); optForbidden.value = 'forbidden';
    kindSel.append(optAll, optDisabled, optForbidden);
    kindSel.onchange = () => { kindFilter = kindSel.value || 'all'; tablePage = 1; paintTable(); };

    const changedLbl = BSUI.el('label', 'chk-label');
    const changedCb = document.createElement('input');
    changedCb.type = 'checkbox'; changedCb.id = 'v1428ChangedOnly';
    changedCb.onchange = () => { changedOnly = Boolean(changedCb.checked); tablePage = 1; paintTable(); };
    const changedOnlyText = document.createElement('span');
    changedLbl.append(changedCb, changedOnlyText);
    filterBar.append(searchInput, kindSel, changedLbl);

    const tableRegion = BSUI.el('div', 'bsu-table-region');
    tableRegion.setAttribute('role', 'region'); tableRegion.tabIndex = 0;
    const table = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    const thName = document.createElement('th'); thName.scope = 'col';
    const thKind = document.createElement('th'); thKind.scope = 'col';
    const thAvail = document.createElement('th'); thAvail.scope = 'col';
    const thWeight = document.createElement('th'); thWeight.scope = 'col';
    headRow.append(thName, thKind, thAvail, thWeight);
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1428Rows';
    table.append(thead, tbody);
    tableRegion.append(table);

    const pager = BSUI.createPager({
      prevId: 'v1428Prev',
      infoId: 'v1428PageOut',
      nextId: 'v1428Next',
      onPrev: () => { if (tablePage > 1) { tablePage--; paintTable(); } },
      onNext: () => { tablePage++; paintTable(); },
    });

    tableCard.append(tableCardTitle, weightNote, filterBar, tableRegion, pager.el);
    ui.tableCardTitle = tableCardTitle;
    ui.weightNote = weightNote;
    ui.searchInput = searchInput;
    ui.kindSel = kindSel;
    ui.optAll = optAll;
    ui.optDisabled = optDisabled;
    ui.optForbidden = optForbidden;
    ui.changedOnlyText = changedOnlyText;
    ui.tableRegion = tableRegion;
    ui.thName = thName;
    ui.thKind = thKind;
    ui.thAvail = thAvail;
    ui.thWeight = thWeight;
    ui.tbody = tbody;
    ui.pager = pager;

    // Collapsible Forbidden Ascendancy tattoos card
    const forbCard = BSUI.el('div', 'bsu-table-card');
    const moreDet = BSUI.el('details', 'bsu-table-details');
    moreDet.id = 'v1428MoreDet';
    moreDet.open = false;
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1428More';
    const forbiddenHint = BSUI.el('p', 'bsu-group-desc');
    forbiddenHint.id = 'v1428ForbiddenHint';

    const forbiddenRegion = BSUI.el('div', 'bsu-table-region');
    forbiddenRegion.setAttribute('role', 'region'); forbiddenRegion.tabIndex = 0;
    const fTable = BSUI.el('table', 'bsu-table');
    const fHead = document.createElement('thead');
    const fHeadRow = document.createElement('tr');
    const fThName = document.createElement('th'); fThName.scope = 'col';
    const fThAvail = document.createElement('th'); fThAvail.scope = 'col';
    const fThWeight = document.createElement('th'); fThWeight.scope = 'col';
    fHeadRow.append(fThName, fThAvail, fThWeight);
    fHead.append(fHeadRow);
    const forbiddenTbody = document.createElement('tbody');
    forbiddenTbody.id = 'v1428ForbiddenRows';
    fTable.append(fHead, forbiddenTbody);
    forbiddenRegion.append(fTable);
    moreDet.append(moreSummary, forbiddenHint, forbiddenRegion);
    forbCard.append(moreDet);
    ui.moreSummary = moreSummary;
    ui.forbiddenHint = forbiddenHint;
    ui.forbiddenRegion = forbiddenRegion;
    ui.fThName = fThName;
    ui.fThAvail = fThAvail;
    ui.fThWeight = fThWeight;
    ui.forbiddenTbody = forbiddenTbody;

    sheet.append(header.el, loadingNotice.el, errNotice.el, blockedBanner.el, formErr.el, live.el, topGrid, tableCard, forbCard);
    root.replaceChildren(sheet);
    applyTexts();
  }

  async function loadData(force = false) {
    if (loaded && !force && hasDraftChanges()) {
      paintAll();
      return;
    }
    const isCurrent = loadReq.begin();
    loading = true;
    loadFailed = false;
    if (ui.loadingNotice) ui.loadingNotice.set(L().loading, true);
    if (ui.errNotice) ui.errNotice.set('', false);

    const res = typeof BS14 !== 'undefined' && typeof BS14.getSection === 'function'
      ? await BS14.getSection(SLUG, { query: { lang: curLang() }, signal: activeSignal, isCurrent })
      : { ok: false, status: 0 };

    if (!isCurrent()) return;
    loading = false;
    if (ui.loadingNotice) ui.loadingNotice.set('', false);

    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      if (ui.errNotice) ui.errNotice.set(L().errLoad, true);
      paintAll();
      return;
    }

    const meta = res.data.meta && typeof res.data.meta === 'object' ? res.data.meta : {};
    metaRows = Array.isArray(meta.rows) ? meta.rows : [];
    metaLeagues = Array.isArray(meta.leagues) ? meta.leagues : [];
    metaAreas = Array.isArray(meta.areas) ? meta.areas : [];
    canEnable = meta.canEnable !== undefined ? Boolean(meta.canEnable) : (metaLeagues.length > 0 && metaAreas.length > 0);
    blockedReasonRu = typeof meta.enableBlockedReasonRu === 'string' ? meta.enableBlockedReasonRu : '';
    blockedReasonEn = typeof meta.enableBlockedReasonEn === 'string' ? meta.enableBlockedReasonEn : '';

    const keepDirty = loaded && !force && hasDraftChanges();
    const freshSaved = configToFlat(res.data.config, metaRows);
    savedFlat = structuredClone(freshSaved);
    if (!keepDirty) {
      draftFlat = structuredClone(freshSaved);
      fieldErrors = {};
      formError = '';
    } else {
      for (const k of Object.keys(freshSaved)) {
        if (!(k in draftFlat)) draftFlat[k] = freshSaved[k];
      }
    }

    loaded = true;
    ensureNavRegistered();
    if (!keepDirty) setBaselineFromSaved();
    paintAll();
    syncNav();
  }

  async function saveNow(opts = {}) {
    if (saving || !loaded) return false;
    if (!validateAllForSave()) return false;

    const payload = flatToConfig(draftFlat);
    saving = true;
    paintAll();

    const res = typeof BS14 !== 'undefined' && typeof BS14.saveSection === 'function'
      ? await BS14.saveSection(SLUG, payload, { skipRevision: opts.skipRevision === true })
      : { ok: false, status: 0 };

    saving = false;
    if (!res || !res.ok || !res.data || res.data.ok === false) {
      const msg = (res && (res.status === 409 || res.code === 'conflict'))
        ? L().errConflict
        : (res?.data?.error || res?.message || L().errSave);
      formError = msg;
      paintAll();
      if (!opts.silentToast) notify(msg, 'err');
      return false;
    }

    const meta = res.data.meta && typeof res.data.meta === 'object' ? res.data.meta : null;
    if (meta) {
      if (Array.isArray(meta.rows)) metaRows = meta.rows;
      if (Array.isArray(meta.leagues)) metaLeagues = meta.leagues;
      if (Array.isArray(meta.areas)) metaAreas = meta.areas;
      if (meta.canEnable !== undefined) canEnable = Boolean(meta.canEnable);
      if (typeof meta.enableBlockedReasonRu === 'string') blockedReasonRu = meta.enableBlockedReasonRu;
      if (typeof meta.enableBlockedReasonEn === 'string') blockedReasonEn = meta.enableBlockedReasonEn;
    }

    const accepted = configToFlat(res.data.config, metaRows);
    Object.assign(savedFlat, accepted);
    Object.assign(draftFlat, accepted);
    fieldErrors = {};
    formError = '';

    if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, accepted);
    }
    paintAll();
    syncNav();
    if (!opts.silentToast) notify(L().toastSaved, 'ok');
    return true;
  }

  function discardDraft() {
    draftFlat = structuredClone(savedFlat);
    fieldErrors = {};
    formError = '';
    paintAll();
    syncNav();
  }

  function enter(root, signal) {
    mount(root);
    active = true;
    activeSignal = signal;
    ensureNavRegistered();
    applyTexts();
    if (!loaded || !hasDraftChanges()) loadData(false);
    else { paintAll(); syncNav(); }
  }

  function localize(root) {
    if (!mounted && root) mount(root);
    applyTexts();
  }

  function leave() {
    active = false;
    activeSignal = undefined;
    loadReq.cancel();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'idols',
      key: SLUG,
      title: { ru: V14_TATTOOS_I18N.ru.title, en: V14_TATTOOS_I18N.en.title },
      desc: {
        ru: 'Возврат отключённых и запретных татуировок на картах Атласа',
        en: 'Restored disabled and forbidden tattoo drops in Atlas maps',
      },
      aliases: 'татуировки запретные маканга ascendancy tattoo forbidden makanga',
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    mount,
    enter,
    localize,
    leave,
    save: saveNow,
    discard: discardDraft,
    isDirty: hasDraftChanges,
    getState: () => ({
      loaded,
      draft: structuredClone(draftFlat),
      saved: structuredClone(savedFlat),
      rows: metaRows.length,
      leagues: [...metaLeagues],
      areas: metaAreas.length,
    }),
  };
})();

if (typeof window !== 'undefined') window.v14Tattoos = v14Tattoos;
