// Balance Studio V14-28 Restored tattoos (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_TATTOOS_I18N = {
  ru: {
    btn: 'Возвращённые татуировки',
    title: 'Возвращённые татуировки',
    main: 'Лиги',
    second: 'Отключённые татуировки',
    more: 'Запретные татуировки',
    on: 'Включить',
    preview: 'Примерить',
    retry: 'Повторить',
    search: 'Поиск',
    searchPh: 'Поиск по названию…',
    areaSearch: 'Поиск области Атласа',
    areaSearchPh: 'Фильтр областей…',
    kindLabel: 'Группа',
    kindAll: 'Все группы',
    kindDisabled: 'Отключённые',
    kindForbidden: 'Запретные',
    changedOnly: 'Только изменённые',
    prev: 'Назад',
    next: 'Далее',
    noResults: 'Ничего не найдено',
    areasTitle: 'Области Атласа',
    minLevelLbl: 'Мин. уровень области (1…100)',
    selectAllAreas: 'Выбрать все',
    clearAreas: 'Очистить',
    weightNote: 'Вес от 0 до 1 (шаг 0.01) — относительный вес в валютном пуле убийств монстров, а не вероятность в процентах. Нулевой вес не регистрируется.',
    scopeNote: 'Выпадение ограничивается выбранными активными лигами, проверенными обычными областями Атласа без коллизий и минимальным уровнем зоны.',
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
    thAction: 'Сброс',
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
    previewTitle: 'Предпросмотр активного фильтра дропа',
    previewOff: 'Раздел выключен: в пуле валют будет 0 записей татуировок.',
    previewZeroWeights: 'Раздел включён, но все веса равны 0: в пуле валют будет 0 записей.',
    previewSummary: (w, l, a, lvl) => `Активных записей: ${w} · лиг: ${l} · областей Атласа: ${a} · от ур. ${lvl} (только убийства монстров)`,
    previewWarnMissing: 'Внимание: для активации требуются выбранные активные лиги и проверенные области Атласа.',
    forbiddenHint: 'Заменяют заметный узел Восхождения случайным заметным узлом выбранного класса. Малые узлы отклоняются.',
  },
  en: {
    btn: 'Restored tattoos',
    title: 'Restored tattoos',
    main: 'Leagues',
    second: 'Disabled tattoos',
    more: 'Forbidden tattoos',
    on: 'Enable',
    preview: 'Preview',
    retry: 'Retry',
    search: 'Search',
    searchPh: 'Search by name…',
    areaSearch: 'Search Atlas areas',
    areaSearchPh: 'Filter areas…',
    kindLabel: 'Group',
    kindAll: 'All groups',
    kindDisabled: 'Disabled',
    kindForbidden: 'Forbidden',
    changedOnly: 'Changed only',
    prev: 'Previous',
    next: 'Next',
    noResults: 'No results',
    areasTitle: 'Atlas areas',
    minLevelLbl: 'Min area level (1…100)',
    selectAllAreas: 'Select all',
    clearAreas: 'Clear',
    weightNote: 'Weight from 0 to 1 (step 0.01) is a relative weight in the monster-kill currency pool, not a probability percentage. Zero weights are omitted.',
    scopeNote: 'Drops are strictly restricted to selected active leagues, verified collision-free ordinary Atlas areas, and the minimum area level.',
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
    thAction: 'Reset',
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
    previewTitle: 'Active drop filter preview',
    previewOff: 'Section disabled: 0 tattoo entries will be registered in the currency pool.',
    previewZeroWeights: 'Section enabled, but all weights are 0: 0 entries will be registered.',
    previewSummary: (w, l, a, lvl) => `Active entries: ${w} · leagues: ${l} · Atlas areas: ${a} · lvl ${lvl}+ (monster kills only)`,
    previewWarnMissing: 'Warning: activating requires selected active leagues and verified Atlas areas.',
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
  let rootEl = null;

  let previewOpen = false;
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
    return {
      enabled: false,
      minLevel: '68',
      leagues: '',
      areaIds: '',
    };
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

  function L() {
    return V14_TATTOOS_I18N[curLang()] || V14_TATTOOS_I18N.ru;
  }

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

  function weightKey(id) {
    return 'w:' + id;
  }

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
    for (const id of ids) {
      flat[weightKey(id)] = formatWeightVal(wMap[id]);
    }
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
    if (typeof studioNav === 'undefined') return;
    if (typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
  }

  function ensureNavRegistered() {
    if (navRegistered || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navRegistered = true;
    studioNav.register(VIEW_KEY, {
      async save() {
        await saveNow();
      },
      async discard() {
        discardDraft();
      },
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

    if (draftFlat.enabled) {
      if (!canEnable && metaLeagues.length === 0) {
        formError = L().errBlockedEnable;
      } else if (parseListStr(draftFlat.leagues).length === 0) {
        formError = L().errNeedLeagues;
      } else if (parseListStr(draftFlat.areaIds).length === 0) {
        formError = L().errNeedAreas;
      }
    }

    paintErrors();
    return Object.keys(fieldErrors).length === 0 && !formError;
  }

  function paintErrors() {
    if (ui.minLevelInput && ui.minLevelErr) {
      const err = fieldErrors.minLevel || '';
      ui.minLevelErr.textContent = err;
      ui.minLevelErr.hidden = !err;
      if (err) {
        ui.minLevelInput.setAttribute('aria-invalid', 'true');
        ui.minLevelInput.setAttribute('aria-describedby', ui.minLevelErr.id);
      } else {
        ui.minLevelInput.removeAttribute('aria-invalid');
        ui.minLevelInput.removeAttribute('aria-describedby');
      }
    }

    if (ui.formErr) {
      ui.formErr.textContent = formError;
      ui.formErr.hidden = !formError;
    }

    for (const [id, ref] of [...weightInputsById.entries(), ...forbiddenInputsById.entries()]) {
      const err = fieldErrors[weightKey(id)] || '';
      if (ref.errEl) {
        ref.errEl.textContent = err;
        ref.errEl.hidden = !err;
      }
      if (ref.input) {
        if (err) {
          ref.input.setAttribute('aria-invalid', 'true');
          if (ref.errEl) ref.input.setAttribute('aria-describedby', ref.errEl.id);
        } else {
          ref.input.removeAttribute('aria-invalid');
          ref.input.removeAttribute('aria-describedby');
        }
      }
    }
  }

  function paintStatusAndPreview() {
    const d = L();
    const wCount = activeWeightCount(draftFlat);
    const lCount = parseListStr(draftFlat.leagues).length;
    const aCount = parseListStr(draftFlat.areaIds).length;
    const lvl = Number(draftFlat.minLevel) || 68;

    if (ui.statusBadge) {
      if (!canEnable && !draftFlat.enabled && metaLeagues.length === 0) {
        ui.statusBadge.textContent = d.statusBlocked;
      } else if (!draftFlat.enabled) {
        ui.statusBadge.textContent = d.statusOff;
      } else if (wCount > 0 && lCount > 0 && aCount > 0) {
        ui.statusBadge.textContent = d.statusOn;
      } else {
        ui.statusBadge.textContent = d.statusIdle;
      }
    }

    if (ui.weightsSummary) {
      ui.weightsSummary.textContent = d.activeWeightsCount(wCount);
    }

    if (ui.leaguesCount) {
      ui.leaguesCount.textContent = d.selectedLeagues(lCount);
    }

    if (ui.areasCount) {
      ui.areasCount.textContent = d.selectedAreas(aCount, metaAreas.length);
    }

    if (ui.blockedBanner) {
      const reason = curLang() === 'en' ? blockedReasonEn : blockedReasonRu;
      const showWarn = !canEnable && !!reason;
      ui.blockedBanner.textContent = showWarn ? reason : '';
      ui.blockedBanner.hidden = !showWarn;
    }

    if (ui.previewBox) {
      ui.previewBox.hidden = !previewOpen;
      if (previewOpen && ui.previewText) {
        if (!draftFlat.enabled) {
          ui.previewText.textContent = d.previewOff;
        } else if (lCount === 0 || aCount === 0) {
          ui.previewText.textContent = d.previewWarnMissing;
        } else if (wCount === 0) {
          ui.previewText.textContent = d.previewZeroWeights;
        } else {
          ui.previewText.textContent = d.previewSummary(wCount, lCount, aCount, lvl);
        }
      }
    }
  }

  function paintLeagues() {
    if (!ui.leaguesList) return;
    const d = L();
    const selected = new Set(parseListStr(draftFlat.leagues));
    const displayLeagues = [...new Set([...metaLeagues, ...selected])].sort();
    ui.leaguesList.replaceChildren();

    if (displayLeagues.length === 0) {
      const p = document.createElement('p');
      p.textContent = d.noLeaguesWarn;
      ui.leaguesList.append(p);
      return;
    }

    for (const lg of displayLeagues) {
      const lbl = document.createElement('label');
      const cb = document.createElement('input');
      cb.type = 'checkbox';
      cb.checked = selected.has(lg);
      cb.disabled = saving || !loaded;
      cb.onchange = () => {
        const next = new Set(parseListStr(draftFlat.leagues));
        if (cb.checked) {
          if (next.size >= 16) {
            cb.checked = false;
            return;
          }
          next.add(lg);
        } else {
          next.delete(lg);
        }
        draftFlat.leagues = formatListStr([...next]);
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
      return String(a.name || '').toLowerCase().includes(q)
        || String(a.id || '').toLowerCase().includes(q);
    });

    if (metaAreas.length === 0) {
      const p = document.createElement('p');
      p.textContent = d.noAreasWarn;
      ui.areasList.append(p);
      return;
    }
    if (filtered.length === 0) {
      const p = document.createElement('p');
      p.textContent = d.noResults;
      ui.areasList.append(p);
      return;
    }

    for (const area of filtered) {
      const lbl = document.createElement('label');
      const cb = document.createElement('input');
      cb.type = 'checkbox';
      cb.checked = selected.has(area.id);
      cb.disabled = saving || !loaded;
      cb.onchange = () => {
        const next = new Set(parseListStr(draftFlat.areaIds));
        if (cb.checked) next.add(area.id);
        else next.delete(area.id);
        draftFlat.areaIds = formatListStr([...next]);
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
    const wrap = document.createElement('div');
    wrap.className = 'v14-tools';

    const input = document.createElement('input');
    input.type = 'number';
    input.id = `${prefix}_${row.id.replace(/[^a-zA-Z0-9_-]/g, '_')}`;
    input.min = '0';
    input.max = '1';
    input.step = '0.01';
    input.placeholder = '0';
    input.setAttribute('aria-label', `${displayRowTitle(row)} — ${d.thWeight}`);
    input.value = draftFlat[k] ?? '';
    input.disabled = saving || !loaded || !row.available;

    const errEl = document.createElement('div');
    errEl.id = input.id + '_err';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    const resetSpan = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.setAttribute('aria-label', d.resetFieldAria(displayRowTitle(row)));
    resetBtn.hidden = !(draftFlat[k] ?? '');
    resetBtn.disabled = saving || !loaded || !row.available;

    const syncPeerInput = (val) => {
      const peerA = weightInputsById.get(row.id);
      const peerB = forbiddenInputsById.get(row.id);
      for (const peer of [peerA, peerB]) {
        if (!peer) continue;
        if (peer.input && peer.input !== input) peer.input.value = val;
        if (peer.resetBtn) peer.resetBtn.hidden = !String(val || '').trim();
      }
    };

    input.oninput = () => {
      const val = String(input.value ?? '').trim();
      draftFlat[k] = val;
      resetBtn.hidden = !val;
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
      resetBtn.hidden = true;
      delete fieldErrors[k];
      syncPeerInput('');
      paintErrors();
      paintStatusAndPreview();
      syncNav();
    };

    resetSpan.append(resetBtn);
    wrap.append(input, resetSpan);
    targetMap.set(row.id, { input, resetBtn, errEl });
    return { wrap, errEl };
  }

  function getFilteredRows() {
    const q = searchQuery.trim().toLowerCase();
    return metaRows.filter(row => {
      if (kindFilter !== 'all' && row.kind !== kindFilter) return false;
      if (changedOnly) {
        const k = weightKey(row.id);
        const cur = String(draftFlat[k] ?? '').trim();
        const orig = String(savedFlat[k] ?? '').trim();
        if (cur === '' && orig === '') return false;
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
    const start = (tablePage - 1) * PAGE_SIZE;
    const slice = filtered.slice(start, start + PAGE_SIZE);

    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.textContent = metaRows.length === 0 ? d.catalogEmpty : d.noResults;
      tr.append(td);
      ui.tbody.append(tr);
    } else {
      for (const row of slice) {
        const tr = document.createElement('tr');

        const tdName = document.createElement('td');
        tdName.textContent = displayRowTitle(row);

        const tdKind = document.createElement('td');
        tdKind.textContent = row.kind === 'forbidden' ? d.kindForbidden : d.kindDisabled;

        const tdAvail = document.createElement('td');
        tdAvail.textContent = row.available ? d.availOk : (row.reason ? `${d.availNo}: ${row.reason}` : d.availNo);

        const tdWeight = document.createElement('td');
        const { wrap, errEl } = createWeightEditorCell(row, 'v1428w', weightInputsById);
        tdWeight.append(wrap, errEl);

        tr.append(tdName, tdKind, tdAvail, tdWeight);
        ui.tbody.append(tr);
      }
    }

    if (ui.pageOut) ui.pageOut.textContent = `${tablePage} / ${totalPages}`;
    if (ui.prevBtn) ui.prevBtn.disabled = tablePage <= 1;
    if (ui.nextBtn) ui.nextBtn.disabled = tablePage >= totalPages;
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
      td.colSpan = 3;
      td.textContent = d.catalogEmpty;
      tr.append(td);
      ui.forbiddenTbody.append(tr);
      return;
    }

    for (const row of forbiddenRows) {
      const tr = document.createElement('tr');
      const tdName = document.createElement('td');
      tdName.textContent = displayRowTitle(row);

      const tdAvail = document.createElement('td');
      tdAvail.textContent = row.available ? d.availOk : (row.reason ? `${d.availNo}: ${row.reason}` : d.availNo);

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
    if (ui.enableCb) {
      ui.enableCb.checked = Boolean(draftFlat.enabled);
      ui.enableCb.disabled = saving || !loaded;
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
    if (ui.titleEl) ui.titleEl.textContent = d.title;
    if (ui.enableLblText) ui.enableLblText.textContent = ' ' + d.on;
    if (ui.previewBtn) ui.previewBtn.textContent = d.preview;
    if (ui.retryBtn) ui.retryBtn.textContent = d.retry;
    if (ui.scopeNote) ui.scopeNote.textContent = d.scopeNote;
    if (ui.weightNote) ui.weightNote.textContent = d.weightNote;
    if (ui.mainHeading) ui.mainHeading.textContent = d.main;
    if (ui.areasHeading) ui.areasHeading.textContent = d.areasTitle;
    if (ui.minLevelLblText) ui.minLevelLblText.textContent = d.minLevelLbl;
    if (ui.areaSearchLblText) ui.areaSearchLblText.textContent = d.areaSearch;
    if (ui.areaSearchInput) ui.areaSearchInput.placeholder = d.areaSearchPh;
    if (ui.selectAllAreasBtn) ui.selectAllAreasBtn.textContent = d.selectAllAreas;
    if (ui.clearAreasBtn) ui.clearAreasBtn.textContent = d.clearAreas;
    if (ui.secondHeading) ui.secondHeading.textContent = d.second;
    if (ui.searchLblText) ui.searchLblText.textContent = d.search;
    if (ui.searchInput) ui.searchInput.placeholder = d.searchPh;
    if (ui.kindLblText) ui.kindLblText.textContent = d.kindLabel;
    if (ui.optAll) ui.optAll.textContent = d.kindAll;
    if (ui.optDisabled) ui.optDisabled.textContent = d.kindDisabled;
    if (ui.optForbidden) ui.optForbidden.textContent = d.kindForbidden;
    if (ui.changedOnlyText) ui.changedOnlyText.textContent = ' ' + d.changedOnly;
    if (ui.tableRegion) ui.tableRegion.setAttribute('aria-label', d.resultsRegion);
    if (ui.thName) ui.thName.textContent = d.thName;
    if (ui.thKind) ui.thKind.textContent = d.thKind;
    if (ui.thAvail) ui.thAvail.textContent = d.thAvail;
    if (ui.thWeight) ui.thWeight.textContent = d.thWeight;
    if (ui.prevBtn) ui.prevBtn.textContent = d.prev;
    if (ui.nextBtn) ui.nextBtn.textContent = d.next;
    if (ui.moreSummary) ui.moreSummary.textContent = d.more;
    if (ui.forbiddenHint) ui.forbiddenHint.textContent = d.forbiddenHint;
    if (ui.forbiddenRegion) ui.forbiddenRegion.setAttribute('aria-label', d.forbiddenRegion);
    if (ui.fThName) ui.fThName.textContent = d.thName;
    if (ui.fThAvail) ui.fThAvail.textContent = d.thAvail;
    if (ui.fThWeight) ui.fThWeight.textContent = d.thWeight;
    if (ui.previewHeading) ui.previewHeading.textContent = d.previewTitle;
    if (ui.loadingEl) ui.loadingEl.textContent = d.loading;
    if (ui.errMsgEl) ui.errMsgEl.textContent = d.errLoad;
    paintAll();
  }

  function mount(root) {
    if (!root) return;
    rootEl = root;
    if (mounted) return;
    mounted = true;

    let titleEl = root.querySelector('#v1428Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1428Title';
      titleEl.setAttribute('tabindex', '-1');
      root.append(titleEl);
    }
    ui.titleEl = titleEl;

    // Top controls bar
    const topBar = document.createElement('div');
    topBar.className = 'v14-tools';

    const enableLbl = document.createElement('label');
    const enableCb = document.createElement('input');
    enableCb.type = 'checkbox';
    enableCb.id = 'v1428On';
    enableCb.checked = false;
    enableCb.onchange = () => {
      draftFlat.enabled = Boolean(enableCb.checked);
      formError = '';
      paintErrors();
      paintStatusAndPreview();
      syncNav();
    };
    const enableLblText = document.createElement('span');
    enableLbl.append(enableCb, enableLblText);
    ui.enableCb = enableCb;
    ui.enableLblText = enableLblText;

    const previewBtn = document.createElement('button');
    previewBtn.type = 'button';
    previewBtn.className = 'btn-sm';
    previewBtn.id = 'v1428PreviewBtn';
    previewBtn.onclick = () => {
      previewOpen = !previewOpen;
      paintStatusAndPreview();
    };
    ui.previewBtn = previewBtn;

    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1428Status';
    statusBadge.className = 'badge';
    ui.statusBadge = statusBadge;

    const weightsSummary = document.createElement('span');
    weightsSummary.id = 'v1428WeightCount';
    ui.weightsSummary = weightsSummary;

    topBar.append(enableLbl, previewBtn, statusBadge, weightsSummary);

    // Loading / error state
    const loadingEl = document.createElement('p');
    loadingEl.id = 'v1428Loading';
    loadingEl.hidden = true;
    ui.loadingEl = loadingEl;

    const errBox = document.createElement('div');
    errBox.id = 'v1428LoadErr';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;
    const errMsgEl = document.createElement('span');
    const retryBtn = document.createElement('button');
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    retryBtn.id = 'v1428RetryBtn';
    retryBtn.onclick = () => loadData(true);
    errBox.append(errMsgEl, document.createTextNode(' '), retryBtn);
    ui.errBox = errBox;
    ui.errMsgEl = errMsgEl;
    ui.retryBtn = retryBtn;

    const blockedBanner = document.createElement('div');
    blockedBanner.id = 'v1428BlockedBanner';
    blockedBanner.setAttribute('role', 'status');
    blockedBanner.hidden = true;
    ui.blockedBanner = blockedBanner;

    const formErr = document.createElement('div');
    formErr.id = 'v1428FormErr';
    formErr.setAttribute('role', 'alert');
    formErr.hidden = true;
    ui.formErr = formErr;

    const scopeNote = document.createElement('p');
    scopeNote.id = 'v1428ScopeNote';
    ui.scopeNote = scopeNote;

    const weightNote = document.createElement('p');
    weightNote.id = 'v1428WeightNote';
    ui.weightNote = weightNote;

    // Preview card
    const previewBox = document.createElement('div');
    previewBox.id = 'v1428PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = true;
    const previewHeading = document.createElement('strong');
    const previewText = document.createElement('div');
    previewText.id = 'v1428PreviewText';
    previewBox.append(previewHeading, previewText);
    ui.previewBox = previewBox;
    ui.previewHeading = previewHeading;
    ui.previewText = previewText;

    // Leagues + Areas + MinLevel row
    const scopeRow = document.createElement('div');
    scopeRow.className = 'v14-row';

    // Col 1: Leagues
    const leaguesCol = document.createElement('div');
    const mainHeading = document.createElement('h3');
    mainHeading.id = 'v1428Main';
    const leaguesCount = document.createElement('div');
    leaguesCount.id = 'v1428LeaguesCount';
    const leaguesList = document.createElement('div');
    leaguesList.id = 'v1428LeaguesList';
    leaguesList.className = 'v14-tools';
    leaguesCol.append(mainHeading, leaguesCount, leaguesList);
    ui.mainHeading = mainHeading;
    ui.leaguesCount = leaguesCount;
    ui.leaguesList = leaguesList;

    // Col 2: MinLevel
    const lvlCol = document.createElement('div');
    const minLevelLbl = document.createElement('label');
    minLevelLbl.setAttribute('for', 'v1428MinLevel');
    const minLevelLblText = document.createElement('span');
    const minLevelInput = document.createElement('input');
    minLevelInput.type = 'number';
    minLevelInput.id = 'v1428MinLevel';
    minLevelInput.min = '1';
    minLevelInput.max = '100';
    minLevelInput.step = '1';
    minLevelInput.value = '68';
    minLevelInput.oninput = () => {
      draftFlat.minLevel = String(minLevelInput.value ?? '').trim();
      const checkRes = validateMinLevelRaw(draftFlat.minLevel);
      if (checkRes.ok) delete fieldErrors.minLevel;
      else fieldErrors.minLevel = checkRes.message;
      paintErrors();
      paintStatusAndPreview();
      syncNav();
    };
    const minLevelErr = document.createElement('div');
    minLevelErr.id = 'v1428MinLevelErr';
    minLevelErr.setAttribute('role', 'alert');
    minLevelErr.hidden = true;
    minLevelLbl.append(minLevelLblText, minLevelInput);
    lvlCol.append(minLevelLbl, minLevelErr);
    ui.minLevelLblText = minLevelLblText;
    ui.minLevelInput = minLevelInput;
    ui.minLevelErr = minLevelErr;

    // Col 3: Atlas areas summary & quick buttons
    const areasCol = document.createElement('div');
    const areasHeading = document.createElement('h3');
    areasHeading.id = 'v1428AreasTitle';
    const areasCount = document.createElement('div');
    areasCount.id = 'v1428AreasCount';
    const areaTools = document.createElement('div');
    areaTools.className = 'v14-tools';
    const areaSearchLbl = document.createElement('label');
    areaSearchLbl.setAttribute('for', 'v1428AreaQuery');
    const areaSearchLblText = document.createElement('span');
    const areaSearchInput = document.createElement('input');
    areaSearchInput.type = 'search';
    areaSearchInput.id = 'v1428AreaQuery';
    areaSearchInput.maxLength = 80;
    areaSearchInput.oninput = () => {
      areaQuery = String(areaSearchInput.value || '');
      paintAreas();
    };
    areaSearchLbl.append(areaSearchLblText, areaSearchInput);

    const selectAllAreasBtn = document.createElement('button');
    selectAllAreasBtn.type = 'button';
    selectAllAreasBtn.className = 'btn-sm';
    selectAllAreasBtn.id = 'v1428SelectAllAreas';
    selectAllAreasBtn.onclick = () => {
      draftFlat.areaIds = formatListStr(metaAreas.map(a => a.id));
      formError = '';
      paintAreas();
      paintErrors();
      paintStatusAndPreview();
      syncNav();
    };

    const clearAreasBtn = document.createElement('button');
    clearAreasBtn.type = 'button';
    clearAreasBtn.className = 'btn-sm';
    clearAreasBtn.id = 'v1428ClearAreas';
    clearAreasBtn.onclick = () => {
      draftFlat.areaIds = '';
      paintAreas();
      paintStatusAndPreview();
      syncNav();
    };

    areaTools.append(areaSearchLbl, selectAllAreasBtn, clearAreasBtn);
    const areasRegion = document.createElement('div');
    areasRegion.setAttribute('role', 'region');
    areasRegion.setAttribute('tabindex', '0');
    const areasList = document.createElement('div');
    areasList.id = 'v1428AreasList';
    areasList.className = 'v14-tools';
    areasRegion.append(areasList);

    areasCol.append(areasHeading, areasCount, areaTools, areasRegion);
    ui.areasHeading = areasHeading;
    ui.areasCount = areasCount;
    ui.areaSearchLblText = areaSearchLblText;
    ui.areaSearchInput = areaSearchInput;
    ui.selectAllAreasBtn = selectAllAreasBtn;
    ui.clearAreasBtn = clearAreasBtn;
    ui.areasList = areasList;

    scopeRow.append(leaguesCol, lvlCol, areasCol);

    // Main tattoos table section
    const secondHeading = document.createElement('h3');
    secondHeading.id = 'v1428Second';
    ui.secondHeading = secondHeading;

    const filterBar = document.createElement('div');
    filterBar.className = 'v14-tools';

    const searchLbl = document.createElement('label');
    searchLbl.setAttribute('for', 'v1428Query');
    const searchLblText = document.createElement('span');
    const searchInput = document.createElement('input');
    searchInput.type = 'search';
    searchInput.id = 'v1428Query';
    searchInput.maxLength = 80;
    searchInput.oninput = () => {
      searchQuery = String(searchInput.value || '');
      tablePage = 1;
      paintTable();
    };
    searchLbl.append(searchLblText, searchInput);
    ui.searchLblText = searchLblText;
    ui.searchInput = searchInput;

    const kindLbl = document.createElement('label');
    kindLbl.setAttribute('for', 'v1428KindSel');
    const kindLblText = document.createElement('span');
    const kindSel = document.createElement('select');
    kindSel.id = 'v1428KindSel';
    const optAll = document.createElement('option');
    optAll.value = 'all';
    const optDisabled = document.createElement('option');
    optDisabled.value = 'disabled';
    const optForbidden = document.createElement('option');
    optForbidden.value = 'forbidden';
    kindSel.append(optAll, optDisabled, optForbidden);
    kindSel.onchange = () => {
      kindFilter = kindSel.value || 'all';
      tablePage = 1;
      paintTable();
    };
    kindLbl.append(kindLblText, kindSel);
    ui.kindLblText = kindLblText;
    ui.kindSel = kindSel;
    ui.optAll = optAll;
    ui.optDisabled = optDisabled;
    ui.optForbidden = optForbidden;

    const changedLbl = document.createElement('label');
    const changedCb = document.createElement('input');
    changedCb.type = 'checkbox';
    changedCb.id = 'v1428ChangedOnly';
    changedCb.onchange = () => {
      changedOnly = Boolean(changedCb.checked);
      tablePage = 1;
      paintTable();
    };
    const changedOnlyText = document.createElement('span');
    changedLbl.append(changedCb, changedOnlyText);
    ui.changedCb = changedCb;
    ui.changedOnlyText = changedOnlyText;

    filterBar.append(searchLbl, kindLbl, changedLbl);

    const tableRegion = document.createElement('div');
    tableRegion.setAttribute('role', 'region');
    tableRegion.setAttribute('tabindex', '0');
    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    const thName = document.createElement('th');
    thName.setAttribute('scope', 'col');
    const thKind = document.createElement('th');
    thKind.setAttribute('scope', 'col');
    const thAvail = document.createElement('th');
    thAvail.setAttribute('scope', 'col');
    const thWeight = document.createElement('th');
    thWeight.setAttribute('scope', 'col');
    headRow.append(thName, thKind, thAvail, thWeight);
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1428Rows';
    table.append(thead, tbody);
    tableRegion.append(table);
    ui.tableRegion = tableRegion;
    ui.thName = thName;
    ui.thKind = thKind;
    ui.thAvail = thAvail;
    ui.thWeight = thWeight;
    ui.tbody = tbody;

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.id = 'v1428Prev';
    prevBtn.onclick = () => { if (tablePage > 1) { tablePage--; paintTable(); } };
    const pageOut = document.createElement('output');
    pageOut.id = 'v1428PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    const nextBtn = document.createElement('button');
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.id = 'v1428Next';
    nextBtn.onclick = () => { tablePage++; paintTable(); };
    pager.append(prevBtn, pageOut, nextBtn);
    ui.prevBtn = prevBtn;
    ui.pageOut = pageOut;
    ui.nextBtn = nextBtn;

    // Closed details for Forbidden tattoos (7 classes)
    const moreDet = document.createElement('details');
    moreDet.id = 'v1428MoreDet';
    moreDet.open = false;
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1428More';
    const forbiddenHint = document.createElement('p');
    forbiddenHint.id = 'v1428ForbiddenHint';

    const forbiddenRegion = document.createElement('div');
    forbiddenRegion.setAttribute('role', 'region');
    forbiddenRegion.setAttribute('tabindex', '0');
    const fTable = document.createElement('table');
    const fHead = document.createElement('thead');
    const fHeadRow = document.createElement('tr');
    const fThName = document.createElement('th');
    fThName.setAttribute('scope', 'col');
    const fThAvail = document.createElement('th');
    fThAvail.setAttribute('scope', 'col');
    const fThWeight = document.createElement('th');
    fThWeight.setAttribute('scope', 'col');
    fHeadRow.append(fThName, fThAvail, fThWeight);
    fHead.append(fHeadRow);
    const forbiddenTbody = document.createElement('tbody');
    forbiddenTbody.id = 'v1428ForbiddenRows';
    fTable.append(fHead, forbiddenTbody);
    forbiddenRegion.append(fTable);
    moreDet.append(moreSummary, forbiddenHint, forbiddenRegion);
    ui.moreDet = moreDet;
    ui.moreSummary = moreSummary;
    ui.forbiddenHint = forbiddenHint;
    ui.forbiddenRegion = forbiddenRegion;
    ui.fThName = fThName;
    ui.fThAvail = fThAvail;
    ui.fThWeight = fThWeight;
    ui.forbiddenTbody = forbiddenTbody;

    root.append(
      topBar,
      loadingEl,
      errBox,
      blockedBanner,
      formErr,
      scopeNote,
      weightNote,
      previewBox,
      scopeRow,
      secondHeading,
      filterBar,
      tableRegion,
      pager,
      moreDet
    );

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
    if (ui.loadingEl) {
      ui.loadingEl.textContent = L().loading;
      ui.loadingEl.hidden = false;
    }
    if (ui.errBox) ui.errBox.hidden = true;

    const res = typeof BS14 !== 'undefined' && typeof BS14.getSection === 'function'
      ? await BS14.getSection(SLUG, { query: { lang: curLang() }, signal: activeSignal, isCurrent })
      : { ok: false, status: 0 };

    if (!isCurrent()) return;
    loading = false;
    if (ui.loadingEl) ui.loadingEl.hidden = true;

    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      if (ui.errMsgEl) ui.errMsgEl.textContent = L().errLoad;
      if (ui.errBox) ui.errBox.hidden = false;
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
    if (!loaded || !hasDraftChanges()) {
      loadData(false);
    } else {
      paintAll();
      syncNav();
    }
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
