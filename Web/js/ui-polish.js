// Shared UI Polish Layer for Balance Studio (7075 Admin + 7076 Guest Portal)
// Zero external dependencies, zero direct network calls, zero native dialogs.
const UI_POLISH_I18N = {
  ru: {
    confirmTitle: 'Подтверждение действия',
    confirmOk: 'Подтвердить',
    confirmCancel: 'Отмена',
    closeLabel: 'Закрыть',
    invalidRange: (min, max) => `Допустимо: ${min} … ${max}`,
    invalidInt: 'Введите целое число',
    invalidNum: 'Введите корректное число',
    unsavedText: 'Несохранённые изменения',
    unsavedDiscard: 'Сбросить',
    unsavedSave: 'Сохранить',
  },
  en: {
    confirmTitle: 'Confirm Action',
    confirmOk: 'Confirm',
    confirmCancel: 'Cancel',
    closeLabel: 'Close',
    invalidRange: (min, max) => `Allowed: ${min} … ${max}`,
    invalidInt: 'Enter a whole number',
    invalidNum: 'Enter a valid number',
    unsavedText: 'Unsaved changes',
    unsavedDiscard: 'Discard',
    unsavedSave: 'Save',
  }
};

(() => {
  const subtabHooks = Object.create(null);
  const safeStorage = {
    get(key) {
      try { return window.localStorage.getItem(key); } catch { return null; }
    },
    set(key, value) {
      try { window.localStorage.setItem(key, value); return true; } catch { return false; }
    },
    remove(key) {
      try { window.localStorage.removeItem(key); return true; } catch { return false; }
    },
    getLang() {
      const primary = this.get('bs_lang');
      if (primary === 'ru' || primary === 'en') return primary;
      const legacy = this.get('bs_portal_lang');
      if (legacy === 'ru' || legacy === 'en') return legacy;
      return 'ru';
    },
    setLang(value) {
      if (value !== 'ru' && value !== 'en') return;
      this.set('bs_lang', value);
      this.remove('bs_portal_lang');
    },
    getJson(key) {
      const raw = this.get(key);
      if (!raw) return {};
      try {
        const parsed = JSON.parse(raw);
        return parsed && typeof parsed === 'object' && !Array.isArray(parsed) ? parsed : {};
      } catch {
        return {};
      }
    },
    getSubtab(mapKey, name) {
      const v = this.getJson(mapKey)[name];
      return typeof v === 'string' && v ? v : null;
    },
    resolveSubtab(mapKey, name, explicit, allowed) {
      if (allowed.includes(explicit)) return explicit;
      const saved = this.getSubtab(mapKey, name);
      return allowed.includes(saved) ? saved : allowed[0];
    },
    setSubtab(mapKey, name, value) {
      if (!name) return;
      const map = this.getJson(mapKey);
      if (value == null || value === '') delete map[name];
      else map[name] = String(value);
      try { window.localStorage.setItem(mapKey, JSON.stringify(map)); } catch {}
      if (typeof subtabHooks[mapKey] === 'function') {
        try { subtabHooks[mapKey](name, value); } catch {}
      }
    },
    onSubtabChange(mapKey, fn) {
      if (mapKey) subtabHooks[mapKey] = fn;
    },
    writeUrlHash(hash, replace = false, canonical = false) {
      try {
        const clean = String(hash || '').replace(/^#+/, '');
        const targetHash = clean ? '#' + clean : '';
        const loc = window.location;
        if (!loc || !window.history) return;
        const curHash = loc.hash || '';
        const hasQueryRoute = /(?:^\?|&)(?:tab|view|sub|subtab)=/i.test(loc.search || '');
        const remainingSearch = hasQueryRoute ? '' : (loc.search || '');
        const fullNext = (loc.pathname || '/') + remainingSearch + targetHash;
        if (replace) {
          const keepCurrent = (loc.pathname || '/') + (loc.search || '') + curHash;
          window.history.replaceState({ bsHash: targetHash }, '', canonical ? fullNext : keepCurrent);
          return;
        }
        if (curHash === targetHash && !hasQueryRoute) return;
        window.history.pushState({ bsHash: targetHash }, '', fullNext);
      } catch {}
    },
    parseUrlRoute(overrideHash) {
      let qTab = '', qView = '', qSub = '';
      if (overrideHash === undefined) {
        try {
          const params = new URLSearchParams(window.location.search || '');
          qTab = (params.get('tab') || '').trim().toLowerCase();
          qView = (params.get('view') || '').trim().toLowerCase();
          qSub = (params.get('sub') || params.get('subtab') || '').trim();
        } catch {}
      }
      let hParts = [], hTab = '', hView = '', hSub = '';
      try {
        const hashSource = overrideHash !== undefined ? String(overrideHash || '') : (window.location.hash || '');
        const rawHash = hashSource.replace(/^#/, '').trim();
        if (rawHash) {
          if (/(?:^|&)(?:tab|view|sub|subtab)=/i.test(rawHash)) {
            const hp = new URLSearchParams(rawHash);
            hTab = (hp.get('tab') || '').trim().toLowerCase();
            hView = (hp.get('view') || '').trim().toLowerCase();
            hSub = (hp.get('sub') || hp.get('subtab') || '').trim();
          } else {
            hParts = rawHash.replace(/^\/+|\/+$/g, '').split('/').filter(Boolean).map(p => {
              try { return decodeURIComponent(p).trim(); } catch { return p.trim(); }
            });
          }
        }
      } catch {}
      return {
        hasUrlTab: !!(qTab || hTab || hParts[0]),
        tab: qTab || hTab || (hParts[0] || '').toLowerCase(),
        view: qView || hView || '',
        sub: qSub || hSub || '',
        hashRest: hParts.slice(1)
      };
    }
  };
  window.bsStorage = safeStorage;
  if (document.documentElement) document.documentElement.lang = safeStorage.getLang();

  window.bsFinishBoot = function bsFinishBoot() {
    try { clearTimeout(window.__bsBootTimer); } catch {}
    document.documentElement?.classList?.remove('bs-booting');
  };

  window.syncStudioHeaderHeight = function syncStudioHeaderHeight() {
    const hdr = document.getElementById?.('studioHeader');
    if (!hdr || !document.documentElement?.style?.setProperty || typeof hdr.getBoundingClientRect !== 'function') return;
    const h = Math.ceil(hdr.getBoundingClientRect().height);
    if (h > 0) document.documentElement.style.setProperty('--bs-hdr-h', `${h}px`);
  };

  const getLang = () => {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    return safeStorage.getLang();
  };
  const uiT = () => UI_POLISH_I18N[getLang()] || UI_POLISH_I18N.ru;
  const reducedMotion = () => window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;

  // One lifetime per visible tab. Re-rendering the same view keeps its pending reads.
  let activeView;
  window.bsView = (key, renew = false) => {
    if (renew || activeView?.key !== key) {
      activeView?.controller.abort();
      const controller = new AbortController();
      activeView = { key, controller };
    }
    return activeView.controller.signal;
  };

  // ---- 2. Unified bottom-right Toast Stack ----
  function inferToastTone(msg, explicitTone) {
    if (explicitTone) return explicitTone;
    const s = String(msg || '').toLowerCase();
    if (/ошибк|не удалось|запрещ|error|failed|denied|invalid|неизвестн|conflict|конфликт/.test(s)) return 'err';
    if (/проверьте|введите|укажите|предупреж|warning|unsaved|несохран|first|сначала/.test(s)) return 'warn';
    if (/сохран|скопиров|восстанов|выдан|примен|сброш|удалён|удален|saved|copied|restored|delivered|applied|reset|deleted|ok/.test(s)) return 'ok';
    return 'info';
  }

  function ensureToastStack() {
    let stack = document.getElementById('bsToastStack');
    if (!stack) {
      stack = document.createElement('div');
      stack.id = 'bsToastStack';
      stack.className = 'bs-toast-stack';
      stack.setAttribute('aria-live', 'polite');
      stack.setAttribute('aria-atomic', 'false');
      // In the editor, notifications belong to the workspace under the toolbar.
      // Only a native modal needs them in the browser's top layer.
      if (document.getElementById('studioFooter')) {
        document.addEventListener('close', () => {
          if (!document.querySelector('dialog:modal')) stack.removeAttribute('popover');
        }, true);
      }
      document.body.appendChild(stack);
    }
    if (typeof stack.showPopover === 'function' &&
        (!document.getElementById('studioFooter') || document.querySelector('dialog:modal'))) {
      stack.setAttribute('popover', 'manual');
      stack.hidePopover();
      stack.showPopover();
    }
    return stack;
  }

  window.bsToast = function bsToast(msg, tone) {
    const text = String(msg ?? '').trim();
    if (!text) return;
    const stack = ensureToastStack();
    const resolvedTone = inferToastTone(text, tone);
    const icons = { ok: '✓', err: '!', warn: '⚠', info: 'i' };

    while (stack.children.length >= 4) {
      stack.firstElementChild?.remove();
    }

    const item = document.createElement('div');
    item.className = 'bs-toast';
    item.dataset.tone = resolvedTone;
    item.setAttribute('role', resolvedTone === 'err' ? 'alert' : 'status');

    const ico = document.createElement('span');
    ico.className = 'bs-toast-ico';
    ico.setAttribute('aria-hidden', 'true');
    ico.textContent = icons[resolvedTone] || icons.info;

    const body = document.createElement('span');
    body.className = 'bs-toast-msg';
    body.textContent = text;

    const closeBtn = document.createElement('button');
    closeBtn.type = 'button';
    closeBtn.className = 'bs-toast-close';
    closeBtn.setAttribute('aria-label', uiT().closeLabel);
    closeBtn.textContent = '×';

    const dismiss = () => {
      if (!item.isConnected) return;
      item.classList.add('leaving');
      setTimeout(() => item.remove(), reducedMotion() ? 0 : 140);
    };
    closeBtn.onclick = dismiss;
    item.append(ico, body, closeBtn);
    stack.appendChild(item);

    const ttl = resolvedTone === 'err' ? 5200 : 3400;
    setTimeout(dismiss, ttl);
  };

  // ---- 3. Dark Confirm Modal (replaces native confirm/alert) ----
  let confirmQueue = Promise.resolve(false);
  function ensureConfirmDialog() {
    let dlg = document.getElementById('bsConfirmDialog');
    if (dlg) return dlg;
    dlg = document.createElement('dialog');
    dlg.id = 'bsConfirmDialog';
    dlg.className = 'bs-confirm-dialog';
    dlg.setAttribute('aria-labelledby', 'bsConfirmTitle');
    dlg.setAttribute('aria-describedby', 'bsConfirmMsg');
    const part = (tag, attributes, ...children) => {
      const el = Object.assign(document.createElement(tag), attributes);
      if (tag === 'button') el.type = 'button';
      el.append(...children);
      return el;
    };
    dlg.append(
      part('div', { className: 'bs-confirm-hdr' },
        part('h3', { id: 'bsConfirmTitle', className: 'bs-confirm-title' }),
        part('button', { id: 'bsConfirmClose', className: 'btn-sm ghost' }, '×')),
      part('div', { id: 'bsConfirmMsg', className: 'bs-confirm-body' }),
      part('div', { className: 'bs-confirm-ftr' },
        part('button', { id: 'bsConfirmCancel', className: 'btn' }),
        part('button', { id: 'bsConfirmOk', className: 'btn primary' }))
    );
    document.body.appendChild(dlg);
    return dlg;
  }

  window.bsConfirm = function bsConfirm(message, opts = {}) {
    const run = () => new Promise(resolve => {
      const t = uiT();
      const dlg = ensureConfirmDialog();
      const titleEl = document.getElementById('bsConfirmTitle');
      const msgEl = document.getElementById('bsConfirmMsg');
      const okBtn = document.getElementById('bsConfirmOk');
      const cancelBtn = document.getElementById('bsConfirmCancel');
      const closeBtn = document.getElementById('bsConfirmClose');
      const prevFocus = document.activeElement;

      titleEl.textContent = opts.title || t.confirmTitle;
      msgEl.textContent = String(message ?? '');
      okBtn.textContent = opts.okText || t.confirmOk;
      cancelBtn.textContent = opts.cancelText || t.confirmCancel;
      closeBtn.setAttribute('aria-label', t.closeLabel);

      const isDanger = opts.danger !== false && /удалить|сброс|восстан|delete|reset|restore|replace|заменить|очист/i.test(String(message ?? ''));
      okBtn.className = isDanger ? 'btn danger' : 'btn primary';

      let settled = false;
      const finish = value => {
        if (settled) return;
        settled = true;
        dlg.removeEventListener('cancel', onCancel);
        dlg.removeEventListener('keydown', onKey);
        dlg.removeEventListener('click', onBackdrop);
        if (dlg.open) dlg.close();
        if (prevFocus && typeof prevFocus.focus === 'function' && prevFocus.isConnected) {
          try { prevFocus.focus({ preventScroll: true }); } catch {}
        }
        resolve(value);
      };

      const onCancel = e => { e.preventDefault(); e.stopPropagation(); finish(false); };
      const onBackdrop = e => { if (e.target === dlg) finish(false); };
      const onKey = e => {
        if (e.key === 'Escape') {
          e.preventDefault();
          e.stopPropagation();
          finish(false);
          return;
        }
        if (e.key === 'Enter' && document.activeElement !== cancelBtn && document.activeElement !== closeBtn) {
          e.preventDefault();
          finish(true);
        }
      };

      okBtn.onclick = () => finish(true);
      cancelBtn.onclick = () => finish(false);
      closeBtn.onclick = () => finish(false);
      dlg.addEventListener('cancel', onCancel);
      dlg.addEventListener('keydown', onKey);
      dlg.addEventListener('click', onBackdrop);

      dlg.showModal();
      okBtn.focus();
    });
    const next = confirmQueue.then(run, run);
    confirmQueue = next.catch(() => false);
    return next;
  };

  // ---- 4. Smart Delayed Skeleton Screens (~120ms threshold) ----
  function loadingSkeleton(kind) {
    const div = cls => {
      const el = document.createElement('div');
      el.className = cls;
      return el;
    };
    const wrap = div('bs-skel-wrap');
    wrap.setAttribute('aria-busy', 'true');
    const bars = (where, cls, n) => {
      for (let i = 0; i < n; i++) where.append(div('bs-skel bs-skel-' + cls));
    };
    if (kind === 'character' || kind === 'builder' || kind === 'ladder') {
      const group = div('bs-skel-' + (kind === 'ladder' ? 'kpis' : kind === 'character' ? 'doll' : 'builder'));
      if (kind === 'character') bars(group, 'box', 2);
      if (kind === 'builder') bars(group, 'col', 3);
      if (kind === 'ladder') bars(group, 'kpi', 5);
      wrap.append(group);
      if (kind === 'ladder') bars(wrap, 'row', 7);
    } else bars(wrap, 'row', kind === 'mtx' ? 8 : 2);
    return wrap;
  }

  window.bsDelayedSkeleton = function bsDelayedSkeleton(host, kind, delayMs = 120, signal = activeView?.controller.signal) {
    let done = false;
    let shown = false;
    const timer = setTimeout(() => {
      if (done || !host || !host.isConnected) return;
      shown = true;
      const skeleton = loadingSkeleton(kind);
      if (host.tagName === 'TBODY') {
        const row = document.createElement('tr'), cell = document.createElement('td');
        cell.colSpan = 99;
        cell.append(skeleton);
        row.append(cell);
        host.replaceChildren(row);
      } else host.replaceChildren(skeleton);
    }, delayMs);
    const stop = () => {
      signal?.removeEventListener('abort', stop);
      done = true;
      clearTimeout(timer);
      return shown;
    };
    signal?.addEventListener('abort', stop, { once:true });
    return stop;
  };

  // ---- 5. Forgiving Numeric Inputs (comma -> decimal point, soft blur hint) ----
  function setInvalidTip(input, msg) {
    const host = input.closest('.field, .stat-pair, .stat-range, .lg-param') || input.parentElement;
    if (!host) return;
    let tip = host.querySelector(':scope > .bs-field-invalid-tip');
    if (!msg) {
      input.classList.remove('is-invalid');
      input.removeAttribute('aria-invalid');
      tip?.remove();
      return;
    }
    input.classList.add('is-invalid');
    input.setAttribute('aria-invalid', 'true');
    if (!tip) {
      tip = document.createElement('div');
      tip.className = 'bs-field-invalid-tip';
      host.appendChild(tip);
    }
    tip.textContent = msg;
  }

  function softValidateNumber(input) {
    if (!input || input.type !== 'number' || input.disabled) return;
    if (input.value === '' && !input.validity.badInput) {
      setInvalidTip(input, '');
      return;
    }
    if (input.validity.badInput) {
      setInvalidTip(input, uiT().invalidNum);
      return;
    }
    const n = input.valueAsNumber;
    if (!Number.isFinite(n)) {
      setInvalidTip(input, uiT().invalidNum);
      return;
    }
    if (input.step === '1' && !Number.isInteger(n)) {
      setInvalidTip(input, uiT().invalidInt);
      return;
    }
    const hasMin = input.min !== '';
    const hasMax = input.max !== '';
    if ((hasMin && n < Number(input.min)) || (hasMax && n > Number(input.max))) {
      setInvalidTip(input, uiT().invalidRange(hasMin ? input.min : '-∞', hasMax ? input.max : '∞'));
      return;
    }
    setInvalidTip(input, '');
  }

  document.addEventListener('beforeinput', e => {
    const el = e.target;
    if (!(el instanceof HTMLInputElement) || el.type !== 'number') return;
    if (e.data && e.data.includes(',')) {
      const normalized = e.data.replace(/,/g, '.');
      if (typeof el.selectionStart === 'number') {
        e.preventDefault();
        const start = el.selectionStart;
        const end = el.selectionEnd ?? start;
        const nextVal = el.value.slice(0, start) + normalized + el.value.slice(end);
        el.value = nextVal;
        el.dispatchEvent(new Event('input', { bubbles: true }));
      }
    }
  });

  document.addEventListener('paste', e => {
    const el = e.target;
    if (!(el instanceof HTMLInputElement) || el.type !== 'number') return;
    const text = e.clipboardData?.getData('text');
    if (text && text.includes(',')) {
      e.preventDefault();
      const cleaned = text.trim().replace(/\s+/g, '').replace(/,/g, '.');
      el.value = cleaned;
      el.dispatchEvent(new Event('input', { bubbles: true }));
    }
  });

  document.addEventListener('input', e => {
    const el = e.target;
    if (el instanceof HTMLInputElement && el.type === 'number' && el.classList.contains('is-invalid')) {
      softValidateNumber(el);
    }
  }, true);

  document.addEventListener('focusout', e => {
    const el = e.target;
    if (el instanceof HTMLInputElement && el.type === 'number') {
      softValidateNumber(el);
    }
  }, true);

  // ---- 6. Universal Esc Layer Closer ----
  document.addEventListener('keydown', e => {
    if (e.key !== 'Escape') return;
    const confirmDlg = document.getElementById('bsConfirmDialog');
    if (confirmDlg?.open || document.getElementById('adminLdModalBackdrop')?.open) return; // native cancel

    const pdFloat = document.querySelector('#pdTipFloat');
    if (pdFloat) { pdFloat.remove(); return; }

    const openExport = document.querySelector('.pn-export-menu:not(.hidden)');
    if (openExport) {
      openExport.classList.add('hidden');
      openExport.closest('.pn-export-wrap')?.querySelector('[data-export-toggle]')?.setAttribute('aria-expanded', 'false');
      return;
    }

    const chgPop = document.getElementById('changeNavPopover');
    if (chgPop && !chgPop.classList.contains('hidden')) {
      chgPop.classList.add('hidden');
      document.getElementById('hdrModified')?.setAttribute('aria-expanded', 'false');
      return;
    }

    const conSuggest = document.getElementById('conSuggest');
    if (conSuggest && !conSuggest.classList.contains('hidden')) {
      conSuggest.classList.add('hidden');
      return;
    }

    const scSuggest = document.getElementById('scRewardSuggest');
    if (scSuggest && !scSuggest.classList.contains('hidden')) {
      scSuggest.classList.add('hidden');
      return;
    }

    const modals = [...document.querySelectorAll('.modal-backdrop:not(.hidden)')];
    if (modals.length) {
      const topModal = modals[modals.length - 1];
      const closeBtn = topModal.querySelector('#btnCloseModModal, #btnClosePresetModal, #btnCloseCraftModModal, #btnCloseChModal, #btnPLdClose');
      if (closeBtn) closeBtn.click();
      else topModal.classList.add('hidden');
    }
  });

  // ---- 7. Shared UI Polish Localization & Init ----
  window.localizeUiPolish = function localizeUiPolish() {
    if (window.bsAdmin) return;
    const t = uiT();
    const uTxt = document.getElementById('bsUnsavedText');
    const uDis = document.getElementById('btnUnsavedDiscard');
    const uSav = document.getElementById('btnUnsavedSave');
    if (uTxt) uTxt.textContent = t.unsavedText;
    if (uDis) uDis.textContent = t.unsavedDiscard;
    if (uSav) uSav.textContent = t.unsavedSave;
  };

  function initPolish() {
    const hdr = document.getElementById?.('studioHeader');
    if (hdr) {
      window.syncStudioHeaderHeight();
      if (typeof ResizeObserver !== 'undefined') {
        new ResizeObserver(() => window.syncStudioHeaderHeight()).observe(hdr);
      }
      window.addEventListener?.('resize', window.syncStudioHeaderHeight);
    }
    window.localizeUiPolish();
    document.addEventListener('click', e => {
      const collapseBtn = e.target?.closest?.('[data-bs-collapse]');
      if (collapseBtn) {
        const id = collapseBtn.getAttribute('data-bs-collapse');
        const body = id ? document.getElementById(id) : null;
        if (body) {
          const willOpen = body.classList.contains('hidden');
          body.classList.toggle('hidden', !willOpen);
          collapseBtn.setAttribute('aria-expanded', String(willOpen));
        }
        return;
      }
      const jumpBtn = e.target?.closest?.('[data-scroll-to]');
      if (jumpBtn) {
        const targetId = jumpBtn.getAttribute('data-scroll-to');
        const target = targetId ? document.getElementById(targetId) : null;
        if (target) {
          for (let cur = target; cur; cur = cur.parentElement) {
            if (cur.tagName === 'DETAILS') cur.open = true;
            if (cur.classList?.contains('bs-collapse-body') && cur.classList.contains('hidden')) {
              cur.classList.remove('hidden');
              if (cur.id) document.querySelector(`[data-bs-collapse="${cur.id}"]`)?.setAttribute('aria-expanded', 'true');
            }
          }
          target.scrollIntoView?.({ behavior: reducedMotion() ? 'auto' : 'smooth', block: 'start' });
          target.classList?.add('bs-search-highlight');
          setTimeout(() => target.classList?.remove('bs-search-highlight'), 1800);
        }
      }
    });
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', initPolish);
  else initPolish();
})();
