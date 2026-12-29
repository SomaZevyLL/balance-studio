// Single Source of Truth synchronization bridge across admin tabs (never loaded on guest portal 7076).
const bsSync = (() => {
  const adapters = new Map();
  const listeners = new Map();
  const pendingLoads = new Map();
  const updating = new Set();
  let batchDepth = 0;

  const tr = (ru, en) => (typeof lang !== 'undefined' && lang === 'ru') ? ru : en;

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function countDiffs(a, b) {
    if (Object.is(a, b)) return 0;
    if (a == null || b == null || typeof a !== 'object' || typeof b !== 'object') return 1;
    if (Array.isArray(a) || Array.isArray(b)) {
      if (!Array.isArray(a) || !Array.isArray(b)) return 1;
      const len = Math.max(a.length, b.length);
      let c = 0;
      for (let i = 0; i < len; i++) c += i >= a.length || i >= b.length ? 1 : countDiffs(a[i], b[i]);
      return c;
    }
    const keys = new Set([...Object.keys(a), ...Object.keys(b)]);
    let c = 0;
    for (const k of keys) c += countDiffs(a[k], b[k]);
    return c;
  }

  function register(domain, adapter) {
    if (!domain || !adapter || typeof adapter !== 'object') return null;
    adapters.set(domain, adapter);
    return adapter;
  }

  function has(domain) {
    return adapters.has(domain);
  }

  function get(domain) {
    return adapters.get(domain) || null;
  }

  function domains() {
    return [...adapters.keys()];
  }

  function isBatching() {
    return batchDepth > 0;
  }

  function normalizeList(domainOrList) {
    const raw = Array.isArray(domainOrList) ? domainOrList : [domainOrList];
    return [...new Set(raw.filter(Boolean))];
  }

  function computeDomainDirtyCount(domain) {
    const adapter = adapters.get(domain);
    if (!adapter) return 0;
    if (typeof adapter.isLoaded === 'function' && !adapter.isLoaded()) return 0;
    if (typeof adapter.dirtyCount === 'function') {
      const n = Number(adapter.dirtyCount());
      return Number.isFinite(n) && n > 0 ? Math.floor(n) : 0;
    }
    if (typeof adapter.isDirty === 'function') {
      return adapter.isDirty() ? 1 : 0;
    }
    if (typeof adapter.getSaved === 'function' && typeof adapter.getDraft === 'function') {
      const saved = adapter.getSaved();
      const draft = adapter.getDraft();
      if (saved == null || draft == null) return 0;
      return countDiffs(saved, draft);
    }
    return 0;
  }

  function isDomainDirty(domain) {
    const adapter = adapters.get(domain);
    if (!adapter) return false;
    if (typeof adapter.isLoaded === 'function' && !adapter.isLoaded()) return false;
    if (typeof adapter.isDirty === 'function') return !!adapter.isDirty();
    return computeDomainDirtyCount(domain) > 0;
  }

  function dirtyCount(domainOrList) {
    let total = 0;
    for (const d of normalizeList(domainOrList)) total += computeDomainDirtyCount(d);
    return total;
  }

  function isDirty(domainOrList) {
    for (const d of normalizeList(domainOrList)) {
      if (isDomainDirty(d)) return true;
    }
    return false;
  }

  function countActive(domain, filterKey) {
    const adapter = adapters.get(domain);
    if (!adapter || typeof adapter.countActive !== 'function') return 0;
    const n = Number(adapter.countActive(filterKey));
    return Number.isFinite(n) && n > 0 ? Math.floor(n) : 0;
  }

  function refreshStudioViews(domain, adapter) {
    if (batchDepth > 0 || typeof studioNav === 'undefined') return;
    if (adapter?.view && typeof studioNav.refresh === 'function') {
      studioNav.refresh(adapter.view);
    }
    if (typeof studioNav.refreshLinked === 'function') {
      studioNav.refreshLinked(domain);
    } else if (typeof studioNav.syncUnsavedBar === 'function') {
      studioNav.syncUnsavedBar();
    }
  }

  function dispatchListeners(domain, payload) {
    const subs = listeners.get(domain);
    if (!subs || subs.size === 0) return;
    for (const entry of [...subs]) {
      if (entry.originTag && entry.originTag === payload.origin) continue;
      entry.fn(payload);
    }
  }

  function subscribe(domain, fn, originTag = null) {
    if (!domain || typeof fn !== 'function') return () => {};
    let subs = listeners.get(domain);
    if (!subs) {
      subs = new Set();
      listeners.set(domain, subs);
    }
    const entry = { fn, originTag: originTag || fn.originTag || null };
    subs.add(entry);
    return () => {
      subs.delete(entry);
      if (subs.size === 0) listeners.delete(domain);
    };
  }

  async function ensureLoaded(domain) {
    const adapter = adapters.get(domain);
    if (!adapter) return false;
    if (typeof adapter.isLoaded === 'function' && adapter.isLoaded()) return true;
    if (isDomainDirty(domain)) return true;
    if (pendingLoads.has(domain)) return pendingLoads.get(domain);
    if (typeof adapter.ensureLoaded !== 'function') return true;

    const promise = (async () => {
      try {
        const res = await adapter.ensureLoaded();
        if (typeof adapter.isLoaded === 'function') return !!adapter.isLoaded();
        return res !== false;
      } finally {
        pendingLoads.delete(domain);
      }
    })();
    pendingLoads.set(domain, promise);
    return promise;
  }

  function update(domain, mutatorFn, originTag = 'external') {
    const adapter = adapters.get(domain);
    if (!adapter || typeof mutatorFn !== 'function') return false;
    const draft = typeof adapter.getDraft === 'function' ? adapter.getDraft() : null;
    if (draft == null) return false;

    const origin = originTag || 'external';
    const nextDraft = mutatorFn(draft);
    const activeDraft = nextDraft !== undefined ? nextDraft : (typeof adapter.getDraft === 'function' ? adapter.getDraft() : draft);

    if (origin !== domain && typeof adapter.applyExternal === 'function') {
      updating.add(domain);
      try {
        adapter.applyExternal(activeDraft, { domain, origin, kind: 'draft' });
      } finally {
        updating.delete(domain);
      }
    }

    const finalDraft = typeof adapter.getDraft === 'function' ? adapter.getDraft() : activeDraft;
    dispatchListeners(domain, { domain, draft: finalDraft, origin, kind: 'draft' });
    refreshStudioViews(domain, adapter);
    return true;
  }

  function notify(domain, kind = 'draft', originTag) {
    if (!domain || updating.has(domain)) return;
    const adapter = adapters.get(domain);
    if (!adapter) return;
    const origin = originTag || domain;
    const draft = typeof adapter.getDraft === 'function' ? adapter.getDraft() : null;
    dispatchListeners(domain, { domain, draft, origin, kind });
    refreshStudioViews(domain, adapter);
  }

  function syncNavBaseline(adapter) {
    if (!adapter?.view || adapter.baseline === false || typeof studioNav === 'undefined') return;
    if (typeof studioNav.canBaseline === 'function' && !studioNav.canBaseline(adapter.view)) return;
    if (typeof studioNav.baseline === 'function') studioNav.baseline(adapter.view);
  }

  async function saveMany(domainList, opts = {}) {
    const list = normalizeList(domainList).filter(d => adapters.has(d));
    const dirtyList = list.filter(d => isDomainDirty(d));
    if (dirtyList.length === 0) {
      return { ok: true, saved: [], failed: [], skipped: list };
    }

    const saved = [];
    const failed = [];
    let hadSkippedRevision = false;
    let recordedFinalRevision = false;
    batchDepth++;
    try {
      for (let i = 0; i < dirtyList.length; i++) {
        const domain = dirtyList[i];
        const adapter = adapters.get(domain);
        if (!adapter || typeof adapter.save !== 'function') {
          failed.push({ domain, error: 'missing_save' });
          continue;
        }
        const skipRevision = dirtyList.length > 1 && i < dirtyList.length - 1;
        try {
          const res = await adapter.save({ silentToast: true, skipBadgeRefresh: true, fromBatch: true, skipRevision, ...opts });
          const ok = res === true || (res && typeof res === 'object' && res.ok === true);
          if (ok) {
            saved.push(domain);
            if (skipRevision) hadSkippedRevision = true;
            else recordedFinalRevision = true;
            syncNavBaseline(adapter);
          } else {
            failed.push({ domain, error: (res && typeof res === 'object' && res.error) ? String(res.error) : '' });
          }
        } catch (err) {
          failed.push({ domain, error: err?.message || String(err) });
        }
      }
      if (saved.length > 0 && hadSkippedRevision && !recordedFinalRevision && typeof apiRequest === 'function') {
        try {
          await apiRequest('/api/revisions/commit', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ section: saved[saved.length - 1] || 'system', reason: 'partial_batch_save' })
          });
        } catch {}
      }
    } finally {
      batchDepth--;
    }

    for (const domain of list) {
      refreshStudioViews(domain, adapters.get(domain));
    }
    if (typeof renderStudioChangeBadges === 'function') {
      renderStudioChangeBadges();
    }

    if (failed.length > 0) {
      const names = failed.map(x => x.domain).join(', ');
      const msg = saved.length > 0
        ? tr('Часть разделов не сохранилась: ', 'Some sections failed to save: ') + names
        : tr('Не удалось сохранить изменения: ', 'Failed to save changes: ') + names;
      const single = failed.length === 1 && failed[0].domain.startsWith('v14.') && !saved.length;
      const detail = single && failed[0].error;
      emitToast(detail && !/^[a-z_]+$/.test(detail) ? detail : msg, 'err');
    } else if (saved.length > 0 && !opts?.silentToast) {
      emitToast(tr('Настройки сохранены', 'Settings saved'), 'ok');
    }

    return { ok: failed.length === 0, saved, failed, skipped: list.filter(d => !dirtyList.includes(d)) };
  }

  async function discardMany(domainList, opts = {}) {
    const list = normalizeList(domainList).filter(d => adapters.has(d));
    const dirtyList = list.filter(d => isDomainDirty(d));
    if (dirtyList.length === 0) {
      return { ok: true, discarded: [], failed: [], skipped: list };
    }

    const discarded = [];
    const failed = [];
    batchDepth++;
    try {
      for (const domain of dirtyList) {
        const adapter = adapters.get(domain);
        if (!adapter || typeof adapter.discard !== 'function') {
          failed.push({ domain, error: 'missing_discard' });
          continue;
        }
        try {
          const res = await adapter.discard({ silentToast: true, skipBadgeRefresh: true, fromBatch: true, ...opts });
          if (res === false) {
            failed.push({ domain, error: '' });
          } else {
            discarded.push(domain);
            syncNavBaseline(adapter);
          }
        } catch (err) {
          failed.push({ domain, error: err?.message || String(err) });
        }
      }
    } finally {
      batchDepth--;
    }

    for (const domain of list) {
      refreshStudioViews(domain, adapters.get(domain));
    }
    if (typeof renderStudioChangeBadges === 'function') {
      renderStudioChangeBadges();
    }

    return { ok: failed.length === 0, discarded, failed, skipped: list.filter(d => !dirtyList.includes(d)) };
  }

  return {
    register,
    has,
    get,
    domains,
    countDiffs,
    ensureLoaded,
    subscribe,
    update,
    notify,
    dirtyCount,
    isDirty,
    countActive,
    saveMany,
    discardMany,
    isBatching
  };
})();

if (typeof window !== 'undefined') window.bsSync = bsSync;
