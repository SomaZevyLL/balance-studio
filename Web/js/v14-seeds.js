// Balance Studio V14-31 Abyss Historic jewels seed calculator (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, read-only R section (no save bar), interactive passive tree node picker, zero auto-retry on 429.
const V14_SEEDS_I18N = {
  ru: {
    btn: 'Вневременные самоцветы',
    title: 'Вневременные самоцветы',
    desc: 'Интерактивный калькулятор преобразований узлов пассивного дерева по версии и номеру вневременного самоцвета.',
    main: 'Версия',
    second: 'Номер самоцвета',
    more: 'Узел дерева',
    calc: 'Рассчитать',
    readOnly: 'Только чтение',
    ifAffected: 'Если узел затронут (область действия): расчёт показывает эффект преобразования при попадании узла в радиус или путь самоцвета (принадлежность зависит от гнезда, проложенного пути и класса персонажа).',
    v11PathNote: 'Вневременной самоцвет №11 зависит от проложенного пути от гнезда самоцвета до старта класса персонажа: узел изменяется, только если лежит на этом пути.',
    paramsTitle: 'Параметры расчёта и выбор узла',
    paramsDesc: 'Выберите узел прямо из пассивного дерева по имени или введите его числовой ID (1…65535).',
    resultTitle: 'Результат расчёта',
    resultDesc: 'Показывает заменяемые или добавляемые свойства для выбранной комбинации.',
    nodePlaceholder: 'Например, 26725',
    nodeSearchLbl: 'Поиск узла дерева',
    nodeSearchPh: 'Имя узла или ID (например, Chaos, Life, 26725)…',
    kindAll: 'Все',
    kindKeystone: 'Ключевые',
    kindNotable: 'Значимые',
    kindNormal: 'Малые',
    pickerLoading: 'Загрузка узлов пассивного дерева…',
    pickerUnavailable: 'Граф пассивного дерева недоступен — введите числовой идентификатор узла вручную (1…65535).',
    pickerEmpty: 'Узлы по этому запросу не найдены.',
    pickerCount: (shown, total) => `Показано ${shown} из ${total} узлов`,
    pickedNone: 'Узел не выбран',
    ver7: '7 · Вневременной самоцвет №7',
    ver8: '8 · Вневременной самоцвет №8',
    ver9: '9 · Вневременной самоцвет №9',
    ver10: '10 · Вневременной самоцвет №10',
    ver11: '11 · Вневременной самоцвет №11 (зависимость от пути)',
    loading: 'Вычисление эффекта узла…',
    idleHint: 'Выберите версию (7…11), номер (100…8000) и узел дерева слева, затем нажмите «Рассчитать».',
    modeReplaces: 'Заменяет узел',
    modeAdds: 'Добавляет к узлу',
    conditionalBadge: 'Если узел затронут',
    emptyResult: 'Узел не преобразуется этим самоцветом.',
    thStat: 'Эффект',
    thValue: 'Значение',
    resultsRegion: 'Результат расчёта вневременного самоцвета',
    errVersion: 'Выберите версию от 7 до 11.',
    errSeed: 'Введите целый номер самоцвета от 100 до 8000.',
    errNode: 'Введите целый идентификатор узла от 1 до 65535.',
    errNotFound: 'Узел с указанным идентификатором не найден в пассивном дереве.',
    errRateLimit: 'Превышен лимит расчётов (HTTP 429, не более 10 запросов в секунду). Автоповтор отключён — подождите секунду и нажмите «Повторить».',
    errUnavailable: 'Каталоги самоцветов или пассивного дерева недоступны.',
    errGeneric: 'Не удалось выполнить расчёт.',
    retry: 'Повторить',
    nodeDetailsFmt: (id, name) => name ? `Узел #${id} — ${name}` : `Узел #${id}`,
  },
  en: {
    btn: 'Timeless jewels',
    title: 'Timeless jewels',
    desc: 'Interactive passive tree transformation calculator by Timeless jewel version, seed, and tree node.',
    main: 'Version',
    second: 'Jewel seed',
    more: 'Tree node',
    calc: 'Calculate',
    readOnly: 'Read only',
    ifAffected: 'Scope warning (If affected): calculation shows the node transformation only when the node falls within the jewel radius or path (membership depends on socket, allocated path, and character class).',
    v11PathNote: 'Reclaimed Malevolence (version 11) is path-dependent: it transforms a node only if it lies on the allocated path from the jewel socket to the character class start.',
    paramsTitle: 'Calculation inputs & node picker',
    paramsDesc: 'Pick a passive tree node by name directly below or enter its numeric graph ID (1…65535).',
    resultTitle: 'Calculation result',
    resultDesc: 'Shows replaced or added modifiers for the chosen version, seed, and node.',
    nodePlaceholder: 'e.g. 26725',
    nodeSearchLbl: 'Search tree nodes',
    nodeSearchPh: 'Node name or ID (e.g. Chaos, Life, 26725)…',
    kindAll: 'All',
    kindKeystone: 'Keystones',
    kindNotable: 'Notables',
    kindNormal: 'Small',
    pickerLoading: 'Loading passive tree nodes…',
    pickerUnavailable: 'Passive tree graph unavailable — enter any numeric node ID manually (1…65535).',
    pickerEmpty: 'No tree nodes match your filter.',
    pickerCount: (shown, total) => `Showing ${shown} of ${total} nodes`,
    pickedNone: 'No node selected',
    ver7: '7 · Festering Vengeance',
    ver8: '8 · Extinguishing Grasp',
    ver9: '9 · Baleful Dominion',
    ver10: '10 · Destructive Aspiration',
    ver11: '11 · Reclaimed Malevolence (path-dependent)',
    loading: 'Calculating node transformation…',
    idleHint: 'Choose a version (7…11), seed (100…8000), and passive tree node on the left, then click Calculate.',
    modeReplaces: 'Replaces node',
    modeAdds: 'Adds to node',
    conditionalBadge: 'If affected',
    emptyResult: 'This node is not altered by this jewel.',
    thStat: 'Modifier',
    thValue: 'Value',
    resultsRegion: 'Timeless jewel calculation result',
    errVersion: 'Choose a version from 7 to 11.',
    errSeed: 'Enter a whole seed number from 100 to 8000.',
    errNode: 'Enter a whole node ID from 1 to 65535.',
    errNotFound: 'No passive tree node was found with that ID.',
    errRateLimit: 'Calculation rate limit exceeded (HTTP 429, max 10 requests per second). Auto-retry is disabled — wait a second and click Retry.',
    errUnavailable: 'Timeless jewel or passive tree catalogs are unavailable.',
    errGeneric: 'Calculation failed.',
    retry: 'Retry',
    nodeDetailsFmt: (id, name) => name ? `Node #${id} — ${name}` : `Node #${id}`,
  }
};

const v14Seeds = (() => {
  const VIEW_KEY = 'v1431';
  const SLUG = 'seeds';
  const MAX_PICKER_ROWS = 60;

  let mounted = false;
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let treeCtrl = null;
  let reqGen = 0;

  let versionVal = '7';
  let seedVal = '100';
  let nodeVal = '';
  let loading = false;
  let lastResult = null;
  let lastError = '';
  let lastErrorTone = 'danger';
  let fieldErrors = {};

  let treeNodes = [];
  let treeNodesById = new Map();
  let treeState = 'idle'; // 'idle' | 'loading' | 'ready' | 'failed'
  let pickerQuery = '';
  let pickerKind = 'all';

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
    if (ui.inlineCalcBtn) ui.inlineCalcBtn.disabled = false;
  }

  function abortTreeLoad() {
    if (treeCtrl) {
      try { treeCtrl.abort(); } catch {}
      treeCtrl = null;
    }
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

  async function ensureTreeNodes() {
    if (treeState === 'ready' || treeState === 'loading') return;
    if (typeof apiRequest !== 'function') {
      treeState = 'failed';
      paintPicker();
      return;
    }
    treeState = 'loading';
    paintPicker();
    abortTreeLoad();
    treeCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
    const sig = treeCtrl?.signal;
    let res;
    try {
      res = await apiRequest('/api/trees/graph?tree=character', { method: 'GET', signal: sig });
    } catch {
      res = { ok: false, status: 0 };
    }
    if (!active || sig?.aborted) {
      if (treeState === 'loading') treeState = 'idle';
      return;
    }
    const rawNodes = Array.isArray(res?.data?.nodes) ? res.data.nodes : [];
    if (!res || !res.ok || rawNodes.length === 0) {
      treeState = 'failed';
      paintPicker();
      return;
    }
    const kindRank = { keystone: 0, notable: 1, normal: 2, mastery: 3, jewel: 4 };
    const seen = new Set();
    const list = [];
    for (const n of rawNodes) {
      const gid = Number(n?.graphId);
      const name = String(n?.name || '').trim();
      const kind = String(n?.kind || 'normal');
      if (!Number.isInteger(gid) || gid < 1 || gid > 65535 || seen.has(gid) || !name) continue;
      if (kind === 'classStart' || kind === 'ascendancyStart' || kind === 'mastery') continue;
      seen.add(gid);
      list.push({ graphId: gid, name, kind, search: `${name.toLowerCase()} ${gid}` });
    }
    list.sort((a, b) => (kindRank[a.kind] ?? 9) - (kindRank[b.kind] ?? 9) || a.name.localeCompare(b.name));
    treeNodes = list;
    treeNodesById = new Map(list.map(n => [String(n.graphId), n]));
    treeState = 'ready';
    paintPickedBadge();
    paintPicker();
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
    if (!ui.pathNotice) return;
    const isV11 = String(versionVal) === '11';
    ui.pathNotice.set(isV11 ? d.v11PathNote : '', isV11, 'info');
  }

  function paintPickedBadge() {
    if (!ui.pickedBadge) return;
    const d = L();
    const trimmed = String(nodeVal ?? '').trim();
    if (!trimmed) {
      ui.pickedBadge.textContent = d.pickedNone;
      return;
    }
    const hit = treeNodesById.get(trimmed);
    ui.pickedBadge.textContent = hit ? d.nodeDetailsFmt(hit.graphId, hit.name) : d.nodeDetailsFmt(trimmed, '');
  }

  function kindLabel(k) {
    const d = L();
    if (k === 'keystone') return d.kindKeystone;
    if (k === 'notable') return d.kindNotable;
    if (k === 'normal') return d.kindNormal;
    return k;
  }

  function paintPicker() {
    if (!ui.pickerList) return;
    const d = L();

    for (const [k, btn] of Object.entries(ui.kindBtns || {})) {
      btn.classList.toggle('is-active', pickerKind === k);
      btn.setAttribute('aria-pressed', String(pickerKind === k));
      if (k === 'all') btn.textContent = d.kindAll;
      else if (k === 'keystone') btn.textContent = d.kindKeystone;
      else if (k === 'notable') btn.textContent = d.kindNotable;
      else if (k === 'normal') btn.textContent = d.kindNormal;
    }

    if (treeState === 'loading' || treeState === 'idle') {
      const p = document.createElement('div');
      p.className = 'muted';
      p.textContent = d.pickerLoading;
      ui.pickerList.replaceChildren(p);
      if (ui.pickerMeta) ui.pickerMeta.textContent = '';
      return;
    }

    if (treeState === 'failed' || treeNodes.length === 0) {
      const p = document.createElement('div');
      p.className = 'muted';
      p.textContent = d.pickerUnavailable;
      ui.pickerList.replaceChildren(p);
      if (ui.pickerMeta) ui.pickerMeta.textContent = '';
      return;
    }

    const q = pickerQuery.trim().toLowerCase();
    const matched = treeNodes.filter(n => {
      if (pickerKind !== 'all' && n.kind !== pickerKind) return false;
      if (!q) return true;
      return n.search.includes(q);
    });
    const slice = matched.slice(0, MAX_PICKER_ROWS);
    if (ui.pickerMeta) ui.pickerMeta.textContent = d.pickerCount(slice.length, matched.length);

    if (slice.length === 0) {
      const p = document.createElement('div');
      p.className = 'muted';
      p.textContent = d.pickerEmpty;
      ui.pickerList.replaceChildren(p);
      return;
    }

    const items = slice.map(n => {
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'bsu-node-opt' + (String(n.graphId) === String(nodeVal) ? ' is-selected' : '');
      const nameSpan = document.createElement('span');
      nameSpan.textContent = n.name;
      const metaSpan = document.createElement('small');
      metaSpan.className = 'muted';
      metaSpan.textContent = `${kindLabel(n.kind)} · #${n.graphId}`;
      btn.append(nameSpan, metaSpan);
      btn.onclick = () => {
        nodeVal = String(n.graphId);
        if (ui.nodeInput) ui.nodeInput.value = nodeVal;
        abortInFlight();
        delete fieldErrors.node;
        paintErrors();
        paintPickedBadge();
        paintPicker();
        paintResult();
      };
      return btn;
    });
    ui.pickerList.replaceChildren(...items);
  }

  function paintTexts() {
    const d = L();
    if (ui.hdr) {
      ui.hdr.localize({ title: d.title, desc: d.desc });
      ui.hdr.setStatus(d.readOnly, '');
    }
    if (ui.roBadge) ui.roBadge.textContent = d.readOnly;
    if (ui.scopeNotice) ui.scopeNotice.set(d.ifAffected, true, 'warn');
    if (ui.paramsCard) ui.paramsCard.setHeader(d.paramsTitle, d.paramsDesc);
    if (ui.resultCard) ui.resultCard.setHeader(d.resultTitle, d.resultDesc);
    if (ui.mainLbl) ui.mainLbl.textContent = d.main;
    if (ui.secondLbl) ui.secondLbl.textContent = d.second;
    if (ui.nodeLblText) ui.nodeLblText.textContent = d.more;
    if (ui.nodeInput) ui.nodeInput.placeholder = d.nodePlaceholder;
    if (ui.pickerSearchLbl) ui.pickerSearchLbl.textContent = d.nodeSearchLbl;
    if (ui.pickerSearchIn) ui.pickerSearchIn.placeholder = d.nodeSearchPh;
    if (ui.calcBtn) ui.calcBtn.textContent = d.calc;
    if (ui.inlineCalcBtn) ui.inlineCalcBtn.textContent = d.calc;
    if (ui.verOpts) {
      ui.verOpts[7].textContent = d.ver7;
      ui.verOpts[8].textContent = d.ver8;
      ui.verOpts[9].textContent = d.ver9;
      ui.verOpts[10].textContent = d.ver10;
      ui.verOpts[11].textContent = d.ver11;
    }
    paintPathNote();
    paintPickedBadge();
    paintPicker();
    paintErrors();
    paintResult();
  }

  function paintResult() {
    if (!ui.resultBox) return;
    const d = L();

    if (loading) {
      const p = document.createElement('p');
      p.className = 'muted';
      p.textContent = d.loading;
      ui.resultBox.replaceChildren(p);
      return;
    }

    if (lastError) {
      const box = BSUI.createNotice({
        tone: lastErrorTone || 'danger',
        role: 'alert',
        retryId: 'v1431RetryBtn',
        onAction: () => calculate(),
      });
      box.set(lastError, true, lastErrorTone || 'danger');
      if (box.actionBtn) box.actionBtn.textContent = d.retry;
      ui.resultBox.replaceChildren(box.el);
      return;
    }

    if (!lastResult) {
      const p = document.createElement('p');
      p.className = 'muted';
      p.textContent = d.idleHint;
      ui.resultBox.replaceChildren(p);
      return;
    }

    const wrap = document.createElement('div');
    wrap.className = 'bsu-group-body';

    const head = document.createElement('div');
    head.className = 'bsu-inline-bar';
    const jewelSpan = document.createElement('strong');
    jewelSpan.textContent = `${lastResult.jewelName || ''} · #${lastResult.seed}`;
    const nodeSpan = document.createElement('span');
    nodeSpan.className = 'bsu-base-pill';
    nodeSpan.textContent = d.nodeDetailsFmt(lastResult.node, lastResult.nodeName);
    const condBadge = document.createElement('span');
    condBadge.className = 'badge warn';
    condBadge.textContent = d.conditionalBadge;
    head.append(jewelSpan, nodeSpan, condBadge);
    wrap.append(head);

    if (lastResult.note) {
      const noteBox = BSUI.createNotice({ tone: 'info' });
      noteBox.set(String(lastResult.note), true, 'info');
      wrap.append(noteBox.el);
    }

    const rows = Array.isArray(lastResult.rows) ? lastResult.rows : [];
    if (rows.length === 0) {
      const emptyP = document.createElement('p');
      emptyP.className = 'muted';
      emptyP.setAttribute('role', 'status');
      emptyP.textContent = lastResult.note ? '' : d.emptyResult;
      if (emptyP.textContent) wrap.append(emptyP);
      ui.resultBox.replaceChildren(wrap);
      return;
    }

    const region = document.createElement('div');
    region.className = 'bsu-group-body';
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', d.resultsRegion);
    region.setAttribute('tabindex', '0');

    for (const row of rows) {
      const subHead = document.createElement('div');
      subHead.className = 'bsu-inline-bar';
      const altName = document.createElement('strong');
      altName.textContent = String(row.name || '');
      const modeBadge = document.createElement('span');
      modeBadge.className = 'badge ' + (row.replaces ? 'warn' : 'ok');
      modeBadge.textContent = row.replaces ? d.modeReplaces : d.modeAdds;
      subHead.append(altName, modeBadge);
      region.append(subHead);

      const tblCard = document.createElement('div');
      tblCard.className = 'bsu-table-card';
      const tbl = document.createElement('table');
      tbl.className = 'bsu-table';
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
      tblCard.append(tbl);
      region.append(tblCard);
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
    if (ui.inlineCalcBtn) ui.inlineCalcBtn.disabled = true;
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
    if (ui.inlineCalcBtn) ui.inlineCalcBtn.disabled = false;

    if (!res || !res.ok || !res.data || res.data.ok === false) {
      const d = L();
      const st = Number(res?.status || 0);
      lastErrorTone = 'danger';
      if (st === 404) {
        lastError = d.errNotFound;
      } else if (st === 429) {
        // Explicit 429 rate-limit handling with ZERO automatic retry
        lastError = d.errRateLimit;
        lastErrorTone = 'warn';
      } else if (st === 503) {
        lastError = d.errUnavailable;
        lastErrorTone = 'warn';
      } else if (st === 422) {
        lastError = res?.data?.error || d.errSeed;
      } else {
        lastError = res?.data?.error || res?.message || d.errGeneric;
      }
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

    const titleEl = root.querySelector('#v1431Title');
    root.classList.add('bsu-sheet');

    const calcBtn = document.createElement('button');
    calcBtn.type = 'button';
    calcBtn.className = 'btn primary';
    calcBtn.id = 'v1431CalcBtn';
    calcBtn.onclick = () => calculate();

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1431',
      titleEl,
      titleId: 'v1431Title',
      statusId: 'v1431Status',
      showEnable: false,
      showSaveActions: false,
      badges: [{ id: 'v1431ReadOnly', className: 'bsu-scope-badge' }],
      extraActions: [calcBtn],
    });
    const roBadge = hdr.scopeBadges[0] || null;

    // Prominent scope warning BEFORE calculation
    const scopeNotice = BSUI.createNotice({
      id: 'v1431NoticeBox',
      textId: 'v1431Notice',
      tone: 'warn',
      role: 'note',
    });

    // Dedicated v11 path-dependency callout
    const pathNotice = BSUI.createNotice({
      id: 'v1431PathNote',
      tone: 'info',
      hidden: true,
    });

    const split = document.createElement('div');
    split.className = 'bsu-split-pane';

    // LEFT: Params + Interactive Tree Node Picker
    const paramsCard = BSUI.createGroupCard({ id: 'v1431ParamsCard' });

    const formRow = document.createElement('div');
    formRow.className = 'bsu-form-grid cols-2';

    const verField = document.createElement('div');
    verField.className = 'bsu-field';
    const mainLbl = document.createElement('label');
    mainLbl.id = 'v1431Main';
    mainLbl.setAttribute('for', 'v1431Version');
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
    const verErr = document.createElement('small');
    verErr.className = 'bsu-param-err';
    verErr.id = 'v1431VerErr';
    verErr.setAttribute('role', 'alert');
    verErr.hidden = true;
    verField.append(mainLbl, verSelect, verErr);

    const seedField = document.createElement('div');
    seedField.className = 'bsu-field';
    const secondLbl = document.createElement('label');
    secondLbl.id = 'v1431Second';
    secondLbl.setAttribute('for', 'v1431Seed');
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
    const seedErr = document.createElement('small');
    seedErr.className = 'bsu-param-err';
    seedErr.id = 'v1431SeedErr';
    seedErr.setAttribute('role', 'alert');
    seedErr.hidden = true;
    seedField.append(secondLbl, seedInput, seedErr);

    formRow.append(verField, seedField);

    // Node ID direct field + picked node badge + inline Calculate button
    const nodeField = document.createElement('div');
    nodeField.className = 'bsu-field';
    const nodeLblText = document.createElement('label');
    nodeLblText.id = 'v1431More';
    nodeLblText.setAttribute('for', 'v1431Node');
    const nodeRow = document.createElement('div');
    nodeRow.className = 'bsu-inline-bar';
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
      paintPickedBadge();
      paintPicker();
      paintResult();
    };
    nodeInput.onkeydown = e => {
      if (e.key === 'Enter') {
        e.preventDefault();
        calculate();
      }
    };
    const pickedBadge = document.createElement('span');
    pickedBadge.className = 'bsu-base-pill';
    pickedBadge.id = 'v1431PickedNode';
    const inlineCalcBtn = document.createElement('button');
    inlineCalcBtn.type = 'button';
    inlineCalcBtn.className = 'btn primary';
    inlineCalcBtn.onclick = () => calculate();
    nodeRow.append(nodeInput, pickedBadge, inlineCalcBtn);

    const nodeErr = document.createElement('small');
    nodeErr.className = 'bsu-param-err';
    nodeErr.id = 'v1431NodeErr';
    nodeErr.setAttribute('role', 'alert');
    nodeErr.hidden = true;
    nodeField.append(nodeLblText, nodeRow, nodeErr);

    // Interactive passive tree node picker
    const picker = document.createElement('div');
    picker.className = 'bsu-node-picker';
    const pickerHead = document.createElement('div');
    pickerHead.className = 'bsu-inline-bar';
    const pickerSearchWrap = document.createElement('label');
    pickerSearchWrap.className = 'bsu-inline-group';
    const pickerSearchLbl = document.createElement('span');
    const pickerSearchIn = document.createElement('input');
    pickerSearchIn.type = 'search';
    pickerSearchIn.id = 'v1431NodeSearch';
    pickerSearchIn.maxLength = 60;
    pickerSearchIn.oninput = () => {
      pickerQuery = pickerSearchIn.value || '';
      paintPicker();
    };
    pickerSearchWrap.append(pickerSearchLbl, pickerSearchIn);

    const kindTabs = document.createElement('div');
    kindTabs.className = 'bsu-chip-list';
    const kindBtns = {};
    for (const k of ['all', 'keystone', 'notable', 'normal']) {
      const b = document.createElement('button');
      b.type = 'button';
      b.className = 'bsu-chip' + (k === 'all' ? ' is-active' : '');
      b.onclick = () => { pickerKind = k; paintPicker(); };
      kindBtns[k] = b;
      kindTabs.append(b);
    }
    pickerHead.append(pickerSearchWrap, kindTabs);

    const pickerMeta = document.createElement('small');
    pickerMeta.className = 'muted';
    const pickerList = document.createElement('div');
    pickerList.className = 'bsu-node-list';
    pickerList.id = 'v1431NodeList';
    picker.append(pickerHead, pickerMeta, pickerList);

    paramsCard.body.append(formRow, nodeField, picker);

    // RIGHT: Calculation Result card
    const resultCard = BSUI.createGroupCard({ id: 'v1431ResultCard' });
    const resultBox = document.createElement('div');
    resultBox.id = 'v1431Result';
    resultCard.body.append(resultBox);

    split.append(paramsCard.el, resultCard.el);

    root.replaceChildren(hdr.el, scopeNotice.el, pathNotice.el, split);

    Object.assign(ui, {
      hdr, roBadge, calcBtn, inlineCalcBtn, scopeNotice, pathNotice,
      paramsCard, resultCard,
      mainLbl, verSelect, verOpts, verErr,
      secondLbl, seedInput, seedErr,
      nodeLblText, nodeInput, pickedBadge, nodeErr,
      pickerSearchLbl, pickerSearchIn, kindBtns, pickerMeta, pickerList,
      resultBox,
    });
    paintTexts();
  }

  function enter(root, signal) {
    mount(root);
    active = true;
    viewSignal = signal;
    paintTexts();
    ensureTreeNodes();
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
    abortTreeLoad();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'idols',
      key: SLUG,
      readOnly: true,
      title: { ru: V14_SEEDS_I18N.ru.title, en: V14_SEEDS_I18N.en.title },
      desc: {
        ru: 'Проверить эффект номера вневременного самоцвета на выбранном узле дерева',
        en: 'Preview a Timeless jewel seed effect on a selected passive tree node',
      },
      aliases: 'вневременные самоцветы исторический самоцвет бездна сид timeless abyss seed jewel festering vengeance extinguishing grasp baleful dominion destructive aspiration reclaimed malevolence',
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
    getState: () => ({ v: versionVal, seed: seedVal, node: nodeVal, loading, hasResult: !!lastResult, treeCount: treeNodes.length }),
  };
})();

if (typeof window !== 'undefined') window.v14Seeds = v14Seeds;
