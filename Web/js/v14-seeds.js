// Balance Studio V14-31 Abyss Historic jewels seed calculator (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, read-only R section (no save bar), cancels prior request on seed change without resetting studioSignal.
const V14_SEEDS_I18N = {
  ru: {
    btn: 'Самоцветы Бездны',
    title: 'Самоцветы Бездны',
    main: 'Версия',
    second: 'Номер самоцвета',
    more: 'Узел дерева',
    calc: 'Рассчитать',
    readOnly: 'Только чтение',
    ifAffected: 'Если узел затронут: расчёт показывает эффект преобразования при попадании узла в область действия самоцвета (принадлежность к области зависит от гнезда, пути и класса персонажа).',
    v11PathNote: 'Самоцвет Бездны №11 зависит от проложенного пути от гнезда самоцвета до старта класса персонажа.',
    nodePlaceholder: 'Например, 26725',
    nodeHint: 'Укажите числовой идентификатор узла пассивного дерева (1…65535). Для расчёта не требуется создавать предмет персонажу.',
    ver7: 'Самоцвет Бездны №7',
    ver8: 'Самоцвет Бездны №8',
    ver9: 'Самоцвет Бездны №9',
    ver10: 'Самоцвет Бездны №10',
    ver11: 'Самоцвет Бездны №11 · зависимость от пути',
    loading: 'Вычисление эффекта узла…',
    idleHint: 'Выберите версию (7…11), номер (100…8000) и идентификатор узла дерева, затем нажмите «Рассчитать».',
    modeReplaces: 'Заменяет узел',
    modeAdds: 'Добавляет к узлу',
    conditionalBadge: 'Если узел затронут',
    emptyResult: 'Узел не преобразуется этим самоцветом.',
    thStat: 'Эффект',
    thValue: 'Значение',
    resultsRegion: 'Результат расчёта самоцвета Бездны',
    errVersion: 'Выберите версию от 7 до 11.',
    errSeed: 'Введите целый номер самоцвета от 100 до 8000.',
    errNode: 'Введите целый идентификатор узла от 1 до 65535.',
    errNotFound: 'Узел с указанным идентификатором не найден в пассивном дереве.',
    errRateLimit: 'Превышен лимит расчётов (не более 10 запросов в секунду). Подождите секунду и повторите.',
    errUnavailable: 'Каталоги самоцветов или пассивного дерева недоступны.',
    errGeneric: 'Не удалось выполнить расчёт.',
    retry: 'Повторить',
    nodeDetailsFmt: (id, name) => name ? `Узел #${id} — ${name}` : `Узел #${id}`,
  },
  en: {
    btn: 'Abyss jewels',
    title: 'Abyss jewels',
    main: 'Version',
    second: 'Jewel seed',
    more: 'Tree node',
    calc: 'Calculate',
    readOnly: 'Read only',
    ifAffected: 'If affected: calculation shows the node transformation when the node falls within the jewel radius or path (membership depends on socket, allocated path, and character class).',
    v11PathNote: 'Reclaimed Malevolence (version 11) depends on the allocated path from the jewel socket to the character class start.',
    nodePlaceholder: 'e.g. 26725',
    nodeHint: 'Enter a numeric passive tree node graph ID (1…65535). No in-game item creation is required.',
    ver7: '7 · Festering Vengeance',
    ver8: '8 · Extinguishing Grasp',
    ver9: '9 · Baleful Dominion',
    ver10: '10 · Destructive Aspiration',
    ver11: '11 · Reclaimed Malevolence (path-dependent)',
    loading: 'Calculating node transformation…',
    idleHint: 'Choose a version (7…11), seed (100…8000), and passive tree node ID, then click Calculate.',
    modeReplaces: 'Replaces node',
    modeAdds: 'Adds to node',
    conditionalBadge: 'If affected',
    emptyResult: 'This node is not altered by this jewel.',
    thStat: 'Modifier',
    thValue: 'Value',
    resultsRegion: 'Abyss jewel calculation result',
    errVersion: 'Choose a version from 7 to 11.',
    errSeed: 'Enter a whole seed number from 100 to 8000.',
    errNode: 'Enter a whole node ID from 1 to 65535.',
    errNotFound: 'No passive tree node was found with that ID.',
    errRateLimit: 'Calculation rate limit exceeded (max 10 per second). Wait a second and retry.',
    errUnavailable: 'Timeless jewel or passive tree catalogs are unavailable.',
    errGeneric: 'Calculation failed.',
    retry: 'Retry',
    nodeDetailsFmt: (id, name) => name ? `Node #${id} — ${name}` : `Node #${id}`,
  }
};

const v14Seeds = (() => {
  const VIEW_KEY = 'v1431';
  const SLUG = 'seeds';

  let mounted = false;
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let reqGen = 0;

  let versionVal = '7';
  let seedVal = '100';
  let nodeVal = '';
  let loading = false;
  let lastResult = null;
  let lastError = '';
  let fieldErrors = {};

  const ui = {};

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function L() {
    return V14_SEEDS_I18N[curLang()] || V14_SEEDS_I18N.ru;
  }

  function abortInFlight() {
    reqGen++;
    if (localCtrl) {
      try { localCtrl.abort(); } catch {}
      localCtrl = null;
    }
    loading = false;
    if (ui.calcBtn) ui.calcBtn.disabled = false;
  }

  function createRequestSignal() {
    if (localCtrl) {
      try { localCtrl.abort(); } catch {}
      localCtrl = null;
    }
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

  function validateInputs() {
    const d = L();
    fieldErrors = {};

    const vStr = String(versionVal ?? '').trim();
    const vNum = /^\d+$/.test(vStr) ? Number(vStr) : NaN;
    if (!Number.isInteger(vNum) || vNum < 7 || vNum > 11) {
      fieldErrors.v = d.errVersion;
    }

    const sStr = String(seedVal ?? '').trim();
    const sNum = /^\d+$/.test(sStr) ? Number(sStr) : NaN;
    if (!Number.isInteger(sNum) || sNum < 100 || sNum > 8000) {
      fieldErrors.seed = d.errSeed;
    }

    const nStr = String(nodeVal ?? '').trim();
    const nNum = /^\d+$/.test(nStr) ? Number(nStr) : NaN;
    if (!Number.isInteger(nNum) || nNum < 1 || nNum > 65535) {
      fieldErrors.node = d.errNode;
    }

    paintErrors();
    return Object.keys(fieldErrors).length === 0 ? { v: vNum, seed: sNum, node: nNum } : null;
  }

  function paintErrors() {
    const pairs = [
      ['v', ui.verSelect, ui.verErr],
      ['seed', ui.seedInput, ui.seedErr],
      ['node', ui.nodeInput, ui.nodeErr],
    ];
    for (const [k, el, errEl] of pairs) {
      const msg = fieldErrors[k] || '';
      if (errEl) {
        errEl.textContent = msg;
        errEl.hidden = !msg;
      }
      if (el) {
        if (msg) {
          el.setAttribute('aria-invalid', 'true');
          if (errEl) el.setAttribute('aria-describedby', errEl.id);
        } else {
          el.removeAttribute('aria-invalid');
          el.removeAttribute('aria-describedby');
        }
      }
    }
  }

  function paintPathNote() {
    const d = L();
    if (!ui.pathNote) return;
    const isV11 = String(versionVal) === '11';
    ui.pathNote.textContent = isV11 ? d.v11PathNote : '';
    ui.pathNote.hidden = !isV11;
  }

  function paintTexts() {
    const d = L();
    if (ui.titleEl) ui.titleEl.textContent = d.title;
    if (ui.roBadge) ui.roBadge.textContent = d.readOnly;
    if (ui.noticeEl) ui.noticeEl.textContent = d.ifAffected;
    if (ui.mainLbl) ui.mainLbl.textContent = d.main;
    if (ui.secondLbl) ui.secondLbl.textContent = d.second;
    if (ui.moreSummary) ui.moreSummary.textContent = d.more;
    if (ui.nodeLblText) ui.nodeLblText.textContent = d.more;
    if (ui.nodeInput) ui.nodeInput.placeholder = d.nodePlaceholder;
    if (ui.nodeHint) ui.nodeHint.textContent = d.nodeHint;
    if (ui.calcBtn) ui.calcBtn.textContent = d.calc;
    if (ui.verOpts) {
      ui.verOpts[7].textContent = d.ver7;
      ui.verOpts[8].textContent = d.ver8;
      ui.verOpts[9].textContent = d.ver9;
      ui.verOpts[10].textContent = d.ver10;
      ui.verOpts[11].textContent = d.ver11;
    }
    paintPathNote();
    paintErrors();
    paintResult();
  }

  function paintResult() {
    if (!ui.resultBox) return;
    const d = L();

    if (loading) {
      const p = document.createElement('p');
      p.textContent = d.loading;
      ui.resultBox.replaceChildren(p);
      return;
    }

    if (lastError) {
      const wrap = document.createElement('div');
      wrap.setAttribute('role', 'alert');
      const p = document.createElement('p');
      p.textContent = lastError;
      const retry = document.createElement('button');
      retry.type = 'button';
      retry.className = 'btn-sm';
      retry.id = 'v1431RetryBtn';
      retry.textContent = d.retry;
      retry.onclick = () => calculate();
      wrap.append(p, retry);
      ui.resultBox.replaceChildren(wrap);
      return;
    }

    if (!lastResult) {
      const p = document.createElement('p');
      p.textContent = d.idleHint;
      ui.resultBox.replaceChildren(p);
      return;
    }

    const wrap = document.createElement('div');
    const head = document.createElement('div');
    head.className = 'v14-tools';

    const jewelSpan = document.createElement('strong');
    jewelSpan.textContent = `${lastResult.jewelName || ''} · #${lastResult.seed}`;
    const nodeSpan = document.createElement('span');
    nodeSpan.textContent = d.nodeDetailsFmt(lastResult.node, lastResult.nodeName);
    const condBadge = document.createElement('span');
    condBadge.className = 'badge';
    condBadge.textContent = d.conditionalBadge;
    head.append(jewelSpan, nodeSpan, condBadge);
    wrap.append(head);

    if (lastResult.note) {
      const noteP = document.createElement('p');
      noteP.textContent = String(lastResult.note);
      wrap.append(noteP);
    }

    const rows = Array.isArray(lastResult.rows) ? lastResult.rows : [];
    if (rows.length === 0) {
      const emptyP = document.createElement('p');
      emptyP.setAttribute('role', 'status');
      emptyP.textContent = lastResult.note ? '' : d.emptyResult;
      if (emptyP.textContent) wrap.append(emptyP);
      ui.resultBox.replaceChildren(wrap);
      return;
    }

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', d.resultsRegion);
    region.setAttribute('tabindex', '0');

    for (const row of rows) {
      const subHead = document.createElement('div');
      subHead.className = 'v14-tools';
      const altName = document.createElement('strong');
      altName.textContent = String(row.name || '');
      const modeBadge = document.createElement('span');
      modeBadge.className = 'badge';
      modeBadge.textContent = row.replaces ? d.modeReplaces : d.modeAdds;
      subHead.append(altName, modeBadge);
      region.append(subHead);

      const tbl = document.createElement('table');
      const thead = document.createElement('thead');
      const htr = document.createElement('tr');
      const thStat = document.createElement('th');
      thStat.setAttribute('scope', 'col');
      thStat.textContent = d.thStat;
      const thVal = document.createElement('th');
      thVal.setAttribute('scope', 'col');
      thVal.textContent = d.thValue;
      htr.append(thStat, thVal);
      thead.append(htr);

      const tbody = document.createElement('tbody');
      const stats = Array.isArray(row.stats) ? row.stats : [];
      for (const st of stats) {
        const tr = document.createElement('tr');
        const tdLbl = document.createElement('td');
        tdLbl.textContent = String(st?.label ?? '');
        const tdVal = document.createElement('td');
        tdVal.textContent = String(st?.value ?? '');
        tr.append(tdLbl, tdVal);
        tbody.append(tr);
      }
      tbl.append(thead, tbody);
      region.append(tbl);
    }

    wrap.append(region);
    ui.resultBox.replaceChildren(wrap);
  }

  async function calculate() {
    const valid = validateInputs();
    if (!valid) return false;

    const myGen = ++reqGen;
    const sig = createRequestSignal();
    loading = true;
    lastError = '';
    if (ui.calcBtn) ui.calcBtn.disabled = true;
    paintResult();

    const res = typeof BS14 !== 'undefined' && typeof BS14.getSection === 'function'
      ? await BS14.getSection(SLUG, {
          query: {
            v: String(valid.v),
            seed: String(valid.seed),
            node: String(valid.node),
            lang: curLang(),
          },
          signal: sig,
          isCurrent: () => myGen === reqGen && active && !sig?.aborted,
        })
      : { ok: false, status: 0 };

    if (myGen !== reqGen || sig?.aborted) return false;
    loading = false;
    if (ui.calcBtn) ui.calcBtn.disabled = false;

    if (!res || !res.ok || !res.data || res.data.ok === false) {
      const d = L();
      const st = Number(res?.status || 0);
      if (st === 404) lastError = d.errNotFound;
      else if (st === 429) lastError = d.errRateLimit;
      else if (st === 503) lastError = d.errUnavailable;
      else if (st === 422) lastError = res?.data?.error || d.errSeed;
      else lastError = res?.data?.error || res?.message || d.errGeneric;
      lastResult = null;
      paintResult();
      return false;
    }

    lastResult = res.data;
    lastError = '';
    paintResult();
    return true;
  }

  function mount(root) {
    if (!root || mounted) return;
    mounted = true;

    let titleEl = root.querySelector('#v1431Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1431Title';
      titleEl.setAttribute('tabindex', '-1');
      root.append(titleEl);
    }
    ui.titleEl = titleEl;

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    const roBadge = document.createElement('span');
    roBadge.id = 'v1431ReadOnly';
    roBadge.className = 'badge';
    ui.roBadge = roBadge;

    const calcBtn = document.createElement('button');
    calcBtn.type = 'button';
    calcBtn.className = 'btn-sm';
    calcBtn.id = 'v1431CalcBtn';
    calcBtn.onclick = () => calculate();
    ui.calcBtn = calcBtn;

    topTools.append(roBadge, calcBtn);

    // Mandatory "If affected" notice visible BEFORE calculation
    const noticeEl = document.createElement('p');
    noticeEl.id = 'v1431Notice';
    noticeEl.setAttribute('role', 'note');
    ui.noticeEl = noticeEl;

    const pathNote = document.createElement('p');
    pathNote.id = 'v1431PathNote';
    pathNote.hidden = true;
    ui.pathNote = pathNote;

    // Input grid
    const row = document.createElement('div');
    row.className = 'v14-row';

    // Version select (7..11)
    const verLbl = document.createElement('label');
    verLbl.setAttribute('for', 'v1431Version');
    const mainLbl = document.createElement('span');
    mainLbl.id = 'v1431Main';
    const verSelect = document.createElement('select');
    verSelect.id = 'v1431Version';
    const verOpts = {};
    for (const v of [7, 8, 9, 10, 11]) {
      const opt = document.createElement('option');
      opt.value = String(v);
      verOpts[v] = opt;
      verSelect.append(opt);
    }
    verSelect.value = versionVal;
    verSelect.onchange = () => {
      versionVal = verSelect.value;
      abortInFlight();
      delete fieldErrors.v;
      paintPathNote();
      paintErrors();
      paintResult();
    };
    const verErr = document.createElement('div');
    verErr.id = 'v1431VerErr';
    verErr.setAttribute('role', 'alert');
    verErr.hidden = true;
    verLbl.append(mainLbl, verSelect, verErr);
    ui.mainLbl = mainLbl;
    ui.verSelect = verSelect;
    ui.verOpts = verOpts;
    ui.verErr = verErr;

    // Seed input (100..8000)
    const seedLbl = document.createElement('label');
    seedLbl.setAttribute('for', 'v1431Seed');
    const secondLbl = document.createElement('span');
    secondLbl.id = 'v1431Second';
    const seedInput = document.createElement('input');
    seedInput.type = 'number';
    seedInput.id = 'v1431Seed';
    seedInput.min = '100';
    seedInput.max = '8000';
    seedInput.step = '1';
    seedInput.value = seedVal;
    seedInput.oninput = () => {
      seedVal = String(seedInput.value ?? '').trim();
      abortInFlight();
      delete fieldErrors.seed;
      paintErrors();
      paintResult();
    };
    const seedErr = document.createElement('div');
    seedErr.id = 'v1431SeedErr';
    seedErr.setAttribute('role', 'alert');
    seedErr.hidden = true;
    seedLbl.append(secondLbl, seedInput, seedErr);
    ui.secondLbl = secondLbl;
    ui.seedInput = seedInput;
    ui.seedErr = seedErr;

    // Node input (1..65535)
    const nodeLbl = document.createElement('label');
    nodeLbl.setAttribute('for', 'v1431Node');
    const nodeLblText = document.createElement('span');
    const nodeInput = document.createElement('input');
    nodeInput.type = 'number';
    nodeInput.id = 'v1431Node';
    nodeInput.min = '1';
    nodeInput.max = '65535';
    nodeInput.step = '1';
    nodeInput.value = nodeVal;
    nodeInput.oninput = () => {
      nodeVal = String(nodeInput.value ?? '').trim();
      abortInFlight();
      delete fieldErrors.node;
      paintErrors();
      paintResult();
    };
    nodeInput.onkeydown = e => {
      if (e.key === 'Enter') {
        e.preventDefault();
        calculate();
      }
    };
    const nodeErr = document.createElement('div');
    nodeErr.id = 'v1431NodeErr';
    nodeErr.setAttribute('role', 'alert');
    nodeErr.hidden = true;
    nodeLbl.append(nodeLblText, nodeInput, nodeErr);
    ui.nodeLblText = nodeLblText;
    ui.nodeInput = nodeInput;
    ui.nodeErr = nodeErr;

    row.append(verLbl, seedLbl, nodeLbl);

    // Closed details for Tree node guidance
    const moreDet = document.createElement('details');
    moreDet.id = 'v1431MoreDet';
    moreDet.open = false;
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1431More';
    const nodeHint = document.createElement('p');
    nodeHint.id = 'v1431NodeHint';
    moreDet.append(moreSummary, nodeHint);
    ui.moreDet = moreDet;
    ui.moreSummary = moreSummary;
    ui.nodeHint = nodeHint;

    const resultBox = document.createElement('div');
    resultBox.id = 'v1431Result';
    ui.resultBox = resultBox;

    root.append(topTools, noticeEl, pathNote, row, moreDet, resultBox);
    paintTexts();
  }

  function enter(root, signal) {
    mount(root);
    active = true;
    viewSignal = signal;
    paintTexts();
  }

  function localize(root) {
    if (!mounted && root) mount(root);
    paintTexts();
    if (active && lastResult) calculate();
  }

  function leave() {
    active = false;
    viewSignal = undefined;
    abortInFlight();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'idols',
      key: SLUG,
      readOnly: true,
      title: { ru: V14_SEEDS_I18N.ru.title, en: V14_SEEDS_I18N.en.title },
      desc: {
        ru: 'Проверить эффект номера самоцвета Бездны на выбранном узле дерева',
        en: 'Preview an Abyss jewel seed effect on a selected passive tree node',
      },
      aliases: 'исторический самоцвет бездна сид timeless abyss seed jewel festering vengeance extinguishing grasp baleful dominion destructive aspiration reclaimed malevolence',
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
    calculate,
    getState: () => ({ v: versionVal, seed: seedVal, node: nodeVal, loading, hasResult: !!lastResult }),
  };
})();

if (typeof window !== 'undefined') window.v14Seeds = v14Seeds;
