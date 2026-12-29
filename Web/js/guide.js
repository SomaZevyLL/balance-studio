// ===== QUICK START / GUIDE MODAL (RU + EN) =====
const GUIDE_I18N = {
  ru: {
    btnLabel: 'Гайд',
    btnTitle: 'Быстрый старт и справка по Balance Studio',
    bannerText: 'Впервые в Balance Studio? Короткая памятка: 0 правок при старте, изменения без перезапуска сервера и навигация по вкладкам.',
    bannerOpen: 'Быстрый старт',
    bannerDismiss: 'Скрыть',
    modalTitle: 'Быстрый старт — Balance Studio',
    modalSub: 'Главное за 30 секунд: как применять правки, где смотреть реальные значения и как всё откатить.',
    closeBtn: 'Понятно',
    openSearchBtn: 'Открыть поиск (Ctrl+K)',
    step1Title: 'Безопасный старт',
    step1Body: 'Сразу после установки действует 0 правок — игра остаётся полностью оригинальной (ванильной), пока вы сами не включите или не измените нужный параметр.',
    step2Title: 'Применение на лету',
    step2Body: 'Перезапуск сервера не нужен: правки гемов, пассивного дерева, лута и крафта действуют сразу. Для изменений карт и лиговых механик достаточно открыть новую карту или пересоздать локацию.',
    step3Title: 'Подсказки в игре и Гостевой портал',
    step3Body: 'Клиент Path of Exile всегда рисует оригинальные тексты на предметах и камнях. Актуальные значения правок и автопатчноут для друзей доступны на Гостевом портале (:7076, только чтение).',
    step4Title: 'Отмена правок и профили',
    step4Body: 'Используйте «Профили лиги» в шапке для готовых наборов, «Сервер → История» для отката любого шага и кнопку сброса на каждой вкладке.',
    step5Title: 'Быстрая навигация и карта вкладок',
    step5Body: 'Нажмите Ctrl+K (работает на русской и английской раскладке) для мгновенного поиска любой настройки или перейдите сразу в нужный раздел:',
    grpBuilds: 'Билды и предметы',
    grpLoot: 'Лут и экономика',
    grpWorld: 'Мир и прогресс',
    jumpGems: 'Гемы',
    jumpUniques: 'Уники',
    jumpTrees: 'Деревья',
    jumpLoot: 'Лут',
    jumpGamba: 'Экономика',
    jumpFilter: 'Filter Studio',
    jumpLeagues: 'Лиги',
    jumpDifficulty: 'Сложность',
    jumpCampaign: 'QoL и кампания',
    jumpRevisions: 'История ревизий'
  },
  en: {
    btnLabel: 'Guide',
    btnTitle: 'Quick Start and Balance Studio reference',
    bannerText: 'New to Balance Studio? Quick overview: 0 edits on install, live hot-apply with no restart, and tab shortcuts.',
    bannerOpen: 'Quick Start',
    bannerDismiss: 'Dismiss',
    modalTitle: 'Quick Start — Balance Studio',
    modalSub: 'The essentials in 30 seconds: live edits, in-game tooltips, rollback tools, and fast navigation.',
    closeBtn: 'Got it',
    openSearchBtn: 'Open Search (Ctrl+K)',
    step1Title: 'Safe Vanilla Start',
    step1Body: 'Right after installation there are 0 active edits — the game stays completely vanilla until you explicitly enable or change a setting.',
    step2Title: 'Live Apply Without Restart',
    step2Body: 'No server restart is needed: gem, passive tree, loot, and crafting edits apply immediately. For map or league mechanic changes, simply open a new map or recreate the zone.',
    step3Title: 'In-Game Tooltips & Guest Portal',
    step3Body: 'The Path of Exile client always renders original item and gem text. Real server values and auto-generated patch notes for friends are available on the read-only Guest Portal (:7076).',
    step4Title: 'Rollback & League Profiles',
    step4Body: 'Use "League Profiles" in the header for ready presets, "Server → History" to roll back any change, and the Reset button on every tab.',
    step5Title: 'Quick Navigation & Tab Map',
    step5Body: 'Press Ctrl+K anywhere to jump straight to any setting, or open a core area below:',
    grpBuilds: 'Builds & Items',
    grpLoot: 'Loot & Economy',
    grpWorld: 'World & Progression',
    jumpGems: 'Gems',
    jumpUniques: 'Uniques',
    jumpTrees: 'Passive Trees',
    jumpLoot: 'Loot',
    jumpGamba: 'Economy',
    jumpFilter: 'Filter Studio',
    jumpLeagues: 'Leagues',
    jumpDifficulty: 'Difficulty',
    jumpCampaign: 'QoL & Campaign',
    jumpRevisions: 'Revision History'
  }
};

const GUIDE_SEEN_KEY = 'bs_guide_seen';
let guideInitiator = null;

function guideT() {
  return GUIDE_I18N[typeof lang === 'string' && lang === 'en' ? 'en' : 'ru'] || GUIDE_I18N.ru;
}

function isGuideSeen() {
  return typeof bsStorage !== 'undefined' && bsStorage.get(GUIDE_SEEN_KEY) === '1';
}

function markGuideSeen() {
  if (typeof bsStorage !== 'undefined') bsStorage.set(GUIDE_SEEN_KEY, '1');
  syncGuideSeenUi();
}

function syncGuideSeenUi() {
  const seen = isGuideSeen();
  const banner = $('bsFirstVisitBanner');
  if (banner) banner.classList.toggle('hidden', seen);
  const dot = $('guideUnseenDot');
  if (dot) dot.classList.toggle('hidden', seen);
  const btn = $('btnQuickGuide');
  if (btn) btn.dataset.unseen = seen ? '0' : '1';
}

function renderGuideModalBody() {
  const g = guideT();
  const title = $('guideModalTitle');
  if (title) title.textContent = g.modalTitle;
  const sub = $('guideModalSub');
  if (sub) sub.textContent = g.modalSub;
  const closeBtn = $('btnCloseGuideModal');
  if (closeBtn) closeBtn.textContent = g.closeBtn;
  const searchBtn = $('btnGuideOpenSearch');
  if (searchBtn) searchBtn.textContent = g.openSearchBtn;

  const body = $('guideModalBody');
  if (!body) return;
  const cards = [
    { num: '1', tone: 'ok', title: g.step1Title, text: g.step1Body },
    { num: '2', tone: 'accent', title: g.step2Title, text: g.step2Body },
    { num: '3', tone: 'info', title: g.step3Title, text: g.step3Body },
    { num: '4', tone: 'accent', title: g.step4Title, text: g.step4Body }
  ];
  const groups = [
    {
      label: g.grpBuilds,
      items: [
        { tab: 'combat', view: '', label: studioRoutes.titles.combat[lang === 'en' ? 1 : 0] },
        { tab: 'gems', view: 'gems', label: g.jumpGems },
        { tab: 'uniques', view: '', label: g.jumpUniques },
        { tab: 'trees', view: '', label: g.jumpTrees }
      ]
    },
    {
      label: g.grpLoot,
      items: [
        { tab: 'loot', view: 'loot', label: g.jumpLoot },
        { tab: 'gamba', view: '', label: g.jumpGamba },
        { tab: 'loot', view: 'filter', label: g.jumpFilter }
      ]
    },
    {
      label: g.grpWorld,
      items: [
        { tab: 'leagues', view: '', label: g.jumpLeagues },
        { tab: 'difficulty', view: '', label: g.jumpDifficulty },
        { tab: 'access', view: 'history', label: g.jumpRevisions },
        { tab: 'campaign', view: 'qol', label: g.jumpCampaign }
      ]
    }
  ];

  body.innerHTML = `
    <div class="bs-guide-grid">
      ${cards.map(c => `
        <div class="bs-guide-card" data-tone="${c.tone}">
          <div class="bs-guide-card-head">
            <span class="bs-guide-num">${c.num}</span>
            <h4>${esc(c.title)}</h4>
          </div>
          <p>${esc(c.text)}</p>
        </div>
      `).join('')}
    </div>
    <div class="bs-guide-card bs-guide-nav-card" data-tone="info">
      <div class="bs-guide-card-head">
        <span class="bs-guide-num">5</span>
        <h4>${esc(g.step5Title)}</h4>
      </div>
      <p>${esc(g.step5Body)}</p>
      <div class="bs-guide-map">
        ${groups.map(gr => `
          <div class="bs-guide-map-group">
            <span class="bs-guide-map-lbl">${esc(gr.label)}</span>
            <div class="bs-guide-map-chips">
              ${gr.items.map(it => `<button type="button" class="btn btn-sm bs-guide-jump" data-guide-tab="${it.tab}" data-guide-view="${it.view}">${esc(it.label)}</button>`).join('')}
            </div>
          </div>
        `).join('')}
      </div>
    </div>
  `;

  body.querySelectorAll('[data-guide-tab]').forEach(btn => {
    btn.onclick = () => {
      const tab = btn.dataset.guideTab;
      const view = btn.dataset.guideView || undefined;
      closeGuideModal(false);
      const path = view && view !== tab ? tab + '/' + view : tab;
      openAdminRoute(studioRoutes.canonical(path));
    };
  });
}

function applyLangGuide() {
  const g = guideT();
  const btn = $('btnQuickGuide');
  if (btn) btn.title = g.btnTitle;
  const lbl = $('btnQuickGuideLabel');
  if (lbl) lbl.textContent = g.btnLabel;
  const bTxt = $('bsFirstVisitText');
  if (bTxt) bTxt.textContent = g.bannerText;
  const bOpen = $('btnFirstVisitOpenGuide');
  if (bOpen) bOpen.textContent = g.bannerOpen;
  const bDismiss = $('btnFirstVisitDismiss');
  if (bDismiss) bDismiss.textContent = g.bannerDismiss;
  syncGuideSeenUi();
  const dlg = $('guideModal');
  if (dlg && dlg.open) renderGuideModalBody();
}

function openGuideModal(triggerEl) {
  const dlg = $('guideModal');
  if (!dlg) return;
  guideInitiator = triggerEl instanceof HTMLElement
    ? triggerEl
    : (document.activeElement instanceof HTMLElement ? document.activeElement : $('btnQuickGuide'));
  markGuideSeen();
  renderGuideModalBody();
  dlg.classList.remove('hidden');
  if (typeof dlg.showModal === 'function' && !dlg.open) {
    try { dlg.showModal(); } catch {}
  }
}

function closeGuideModal(restoreFocus = true) {
  const dlg = $('guideModal');
  if (!dlg) return;
  if (dlg.open && typeof dlg.close === 'function') {
    try { dlg.close(); } catch {}
  }
  dlg.classList.add('hidden');
  const target = guideInitiator;
  guideInitiator = null;
  if (restoreFocus && target && target.isConnected) {
    try { target.focus(); } catch {}
  }
}

function initGuide() {
  const hdrBtn = $('btnQuickGuide');
  if (hdrBtn) hdrBtn.onclick = () => openGuideModal(hdrBtn);
  const bannerOpen = $('btnFirstVisitOpenGuide');
  if (bannerOpen) bannerOpen.onclick = () => openGuideModal(hdrBtn || bannerOpen);
  const bannerDismiss = $('btnFirstVisitDismiss');
  if (bannerDismiss) bannerDismiss.onclick = () => markGuideSeen();

  const closeBtn = $('btnCloseGuideModal');
  if (closeBtn) closeBtn.onclick = () => closeGuideModal(true);
  const closeX = $('btnCloseGuideModalX');
  if (closeX) closeX.onclick = () => closeGuideModal(true);
  const searchBtn = $('btnGuideOpenSearch');
  if (searchBtn) {
    searchBtn.onclick = () => {
      closeGuideModal(false);
      $('studioFind')?.click();
    };
  }

  const dlg = $('guideModal');
  if (dlg) {
    dlg.onclick = e => { if (e.target === dlg) closeGuideModal(true); };
    dlg.addEventListener('cancel', e => {
      e.preventDefault();
      closeGuideModal(true);
    });
    dlg.addEventListener('close', () => {
      if (!dlg.classList.contains('hidden')) closeGuideModal(true);
    });
  }
  applyLangGuide();
}
