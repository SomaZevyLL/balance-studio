let qolConvenienceLoaded = false;
let qolConvenienceState = null;

const QOL_CONV_I18N = {
  ru: {
    title: 'Удобство и команды качества жизни',
    badgeOn: n => `${n} актив.`,
    badgeOff: 'Ванильно',
    save: 'Сохранить',
    reset: 'Сбросить',
    sub: 'Независимые постоянные переключатели (по умолчанию выключены) и быстрая справка по чат-командам.',
    swLabel: 'Подавлять украденный Shroud Walker (Headhunter)',
    swHint: 'Гасит телепорт и дым украденного Shroud Walker, не затрагивая мод карты и остальные украденные свойства.',
    swUnavailable: 'Адаптер UniqueBeltsFeature недоступен',
    adLabel: 'Автооткрытие обычных дверей кампании (~30 клеток)',
    adHint: 'Открывает обычные двери, решётки и ломаемые барьеры в актах. Лабиринт, Испытания, боссы, Heist, Incursion и квестовые двери защищены.',
    adSmashables: 'Режим: только ломаемые барьеры',
    algLabel: 'Автоповышение готовых камней',
    algHint: 'Автоматически повышает уровень сокетированных камней, когда хватает опыта, уровня и характеристик. Чтобы остановить прокачку конкретного камня (например, CWDT или Precision), заблокируйте его в игре ПКМ по кнопке «+».',
    cmdsTitle: 'Чат-команды (для админов / локального владельца)',
    cmdRecipes: '/recipes_unlock [all] — рецепты верстака кампании (44) или все (130), на аккаунт + лигу',
    cmdShroud: '/shroud_walker [on|off] — переключить подавление украденного Shroud Walker',
    cmdDoors: '/auto_doors [on|off] — переключить автооткрытие обычных дверей кампании',
    cmdWpReset: '/waypoints_reset <1-10> — откатить вейпоинты и посещения до указанного акта',
    cmdQReset: '/quests_reset <0-10> — откатить квесты кампании после акта (0 = все; смените зону)',
    toastSaved: 'Настройки удобства сохранены.',
    toastReset: 'Настройки удобства сброшены (ванильно).',
    toastErr: 'Не удалось сохранить настройки удобства.',
    confirmReset: 'Сбросить переключатели удобства к ванильным значениям (все ВЫКЛ)?',
  },
  en: {
    title: 'Convenience & QoL Commands',
    badgeOn: n => `${n} active`,
    badgeOff: 'Vanilla',
    save: 'Save',
    reset: 'Reset',
    sub: 'Independent persistent toggles (off by default) and quick reference for chat commands.',
    swLabel: 'Suppress stolen Shroud Walker (Headhunter)',
    swHint: 'Cancels blink and smoke cloud from stolen Shroud Walker without affecting the map mod or other stolen modifiers.',
    swUnavailable: 'UniqueBeltsFeature adapter unavailable',
    adLabel: 'Auto-open ordinary campaign doors (~30 cells)',
    adHint: 'Opens ordinary doors, grates, and smashable barriers in campaign acts. Labyrinth, Trials, boss arenas, Heist, Incursion, and quest doors are excluded.',
    adSmashables: 'Mode: smashables only',
    algLabel: 'Auto-Level Ready Gems',
    algHint: 'Automatically levels up socketed gems once experience, character level, and attribute requirements are met. To hold a specific gem at its current level (e.g. CWDT or Precision), right-click its "+" button in-game to lock it.',
    cmdsTitle: 'Chat Commands (admins / local owner)',
    cmdRecipes: '/recipes_unlock [all] — unlock campaign bench recipes (44) or all (130), per account + league',
    cmdShroud: '/shroud_walker [on|off] — toggle stolen Shroud Walker suppression',
    cmdDoors: '/auto_doors [on|off] — toggle auto-opening ordinary campaign doors',
    cmdWpReset: '/waypoints_reset <1-10> — rollback campaign waypoints and visited areas through act',
    cmdQReset: '/quests_reset <0-10> — rollback campaign quests after act (0 = all; change zone)',
    toastSaved: 'Convenience settings saved.',
    toastReset: 'Convenience settings reset to vanilla.',
    toastErr: 'Failed to save convenience settings.',
    confirmReset: 'Reset convenience toggles back to vanilla defaults (all OFF)?',
  },
};

function qolT() { return QOL_CONV_I18N[lang] || QOL_CONV_I18N.ru; }

async function loadQolConvenience() {
  const r = await apiRequest('/api/qol/config', { cache: 'no-store' });
  if (!r || !r.ok) return;
  qolConvenienceState = r.data;
  qolConvenienceLoaded = true;
  renderQolConvenience();
}

function renderQolConvenience() {
  const card = $('qolConvenienceCard');
  if (!card) return;
  const t = qolT();
  const cfg = (qolConvenienceState && qolConvenienceState.config) || {
    suppressShroudWalker: false,
    autoOpenCampaignDoors: false,
    autoLevelGems: false,
  };
  const meta = (qolConvenienceState && qolConvenienceState.meta) || {};
  const activeCount = (cfg.suppressShroudWalker ? 1 : 0) + (cfg.autoOpenCampaignDoors ? 1 : 0) + (cfg.autoLevelGems ? 1 : 0);

  const badge = $('qolConvBadge');
  if (badge) {
    badge.textContent = activeCount > 0 ? t.badgeOn(activeCount) : t.badgeOff;
    badge.classList.toggle('is-modified', activeCount > 0);
  }
  const title = $('qolConvTitle');
  if (title) title.textContent = t.title;
  const sub = $('qolConvSub');
  if (sub) sub.textContent = t.sub;
  const btnSave = $('btnSaveQolConv');
  if (btnSave) btnSave.textContent = t.save;
  const btnReset = $('btnResetQolConv');
  if (btnReset) btnReset.textContent = t.reset;

  const body = $('qolConvBody');
  if (!body) return;

  const swWarn = meta.shroudWalkerAdapterAvailable === false
    ? `<span class="badge" style="margin-left:8px">${esc(t.swUnavailable)}</span>`
    : '';
  const adMode = meta.autoDoorsMode === 'smashables_only'
    ? `<span class="badge" style="margin-left:8px">${esc(t.adSmashables)}</span>`
    : '';

  card.classList.toggle('is-modified', activeCount > 0);
  body.innerHTML = `
    <div style="display:flex;flex-direction:column;gap:10px;margin-bottom:12px">
      <div class="${cfg.suppressShroudWalker ? 'is-modified' : ''}" style="padding:8px 10px;border:1px solid var(--border);border-radius:var(--radius-sm, 6px)">
        <label class="chk-label" style="margin:0">
          <input type="checkbox" class="bs-toggle" id="qolSuppressShroudWalker" ${cfg.suppressShroudWalker ? 'checked' : ''}>
          <span>${esc(t.swLabel)}</span>${swWarn}
        </label>
        <div style="font-size:12px;color:var(--muted);margin:4px 0 0 28px">${esc(t.swHint)}</div>
      </div>
      <div class="${cfg.autoOpenCampaignDoors ? 'is-modified' : ''}" style="padding:8px 10px;border:1px solid var(--border);border-radius:var(--radius-sm, 6px)">
        <label class="chk-label" style="margin:0">
          <input type="checkbox" class="bs-toggle" id="qolAutoOpenDoors" ${cfg.autoOpenCampaignDoors ? 'checked' : ''}>
          <span>${esc(t.adLabel)}</span>${adMode}
        </label>
        <div style="font-size:12px;color:var(--muted);margin:4px 0 0 28px">${esc(t.adHint)}</div>
      </div>
      <div class="${cfg.autoLevelGems ? 'is-modified' : ''}" style="padding:8px 10px;border:1px solid var(--border);border-radius:var(--radius-sm, 6px)">
        <label class="chk-label" style="margin:0">
          <input type="checkbox" class="bs-toggle" id="qolAutoLevelGems" ${cfg.autoLevelGems ? 'checked' : ''}>
          <span>${esc(t.algLabel)}</span>
        </label>
        <div style="font-size:12px;color:var(--muted);margin:4px 0 0 28px">${esc(t.algHint)}</div>
      </div>
    </div>
    <div style="font-size:12px;color:var(--muted);border-top:1px solid var(--border);padding-top:8px">
      <div style="font-weight:600;color:var(--text);margin-bottom:4px">${esc(t.cmdsTitle)}</div>
      <div style="display:flex;flex-direction:column;gap:3px;font-family:var(--mono, monospace)">
        <div>${esc(t.cmdRecipes)}</div>
        <div>${esc(t.cmdShroud)}</div>
        <div>${esc(t.cmdDoors)}</div>
        <div>${esc(t.cmdWpReset)}</div>
        <div>${esc(t.cmdQReset)}</div>
      </div>
    </div>
  `;
}

function applyLangQolConvenience() {
  renderQolConvenience();
}

function setQolConvenienceVisible(show) {
  const card = $('qolConvenienceCard');
  if (card) card.classList.toggle('hidden', !show);
}

function wireQolConvenienceEvents() {
  const btnSave = $('btnSaveQolConv');
  if (btnSave) {
    btnSave.onclick = async () => {
      const payload = {
        suppressShroudWalker: !!($('qolSuppressShroudWalker')?.checked),
        autoOpenCampaignDoors: !!($('qolAutoOpenDoors')?.checked),
        autoLevelGems: !!($('qolAutoLevelGems')?.checked),
      };
      const r = await apiRequest('/api/qol/save', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });
      if (!r || !r.ok) {
        toast(qolT().toastErr);
        return;
      }
      qolConvenienceState = r.data;
      qolConvenienceLoaded = true;
      renderQolConvenience();
      if (typeof loadRevisions === 'function') loadRevisions();
      toast(qolT().toastSaved);
    };
  }
  const btnReset = $('btnResetQolConv');
  if (btnReset) {
    btnReset.onclick = async () => {
      if (!(await bsConfirm(qolT().confirmReset))) return;
      const r = await apiRequest('/api/qol/reset', { method: 'POST' });
      if (!r || !r.ok) {
        toast(qolT().toastErr);
        return;
      }
      qolConvenienceState = r.data;
      qolConvenienceLoaded = true;
      renderQolConvenience();
      if (typeof loadRevisions === 'function') loadRevisions();
      toast(qolT().toastReset);
    };
  }
}
