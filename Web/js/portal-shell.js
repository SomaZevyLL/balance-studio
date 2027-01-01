// Navigation and visual preferences are independent of the active data view.
window.bsPortalShell = (() => {
  'use strict';
  const { node, button } = window.bsUI;
  const { glyph } = window.bsSprites;
  const $ = id => document.getElementById(id);
  const key = 'bs_portal_layout';
  const layouts = ['eclipse', 'atlas', 'chronicle'];
  const primary = ['home', 'dropfeed', 'ladder', 'patchnotes', 'mirage', 'uniques', 'more'];
  const secondary = ['challenges', 'core', 'cosmetics', 'filter', 'labyrinth', 'trees', 'deaths'];
  const extra = ['home', 'mirage', 'uniques', 'more'];
  const labels = {
    ru: {
      eclipse: 'Затмение', atlas: 'Атлас', chronicle: 'Хроника', layout: 'Раскладка портала',
      home: 'Обзор', dropfeed: 'Находки', ladder: 'Ладдер', patchnotes: 'Правила',
      mirage: 'Мираж', uniques: 'Уники', more: 'Ещё', challenges: 'Достижения',
      core: 'Справочники и ядро', cosmetics: 'Косметика и питомцы', filter: 'Фильтр лута',
      labyrinth: 'Лабиринт', trees: 'Деревья', deaths: 'Разбор смертей',
      sections: 'Разделы', online: 'В сети', connected: 'Сервер доступен', offline: 'Нет связи',
      directory: 'Все разделы', homeSearch: 'сводка лига', mirageSearch: 'фаридун желания сигилы',
      uniquesSearch: 'уникальные предметы избранное тир', moreSearch: 'каталог все разделы'
    },
    en: {
      eclipse: 'Eclipse', atlas: 'Atlas', chronicle: 'Chronicle', layout: 'Portal layout',
      home: 'Overview', dropfeed: 'Finds', ladder: 'Ladder', patchnotes: 'Rules',
      mirage: 'Mirage', uniques: 'Uniques', more: 'More', challenges: 'Achievements',
      core: 'Guides & core', cosmetics: 'Cosmetics & pets', filter: 'Loot filter',
      labyrinth: 'Labyrinth', trees: 'Trees', deaths: 'Death recap',
      sections: 'Sections', online: 'Online', connected: 'Server online', offline: 'Disconnected',
      directory: 'All sections', homeSearch: 'summary league', mirageSearch: 'faridun wishes sigils',
      uniquesSearch: 'unique items favourites favorites tier', moreSearch: 'catalogue all sections'
    }
  };
  function search(lang) {
    const other = labels[lang === 'ru' ? 'en' : 'ru'];
    return extra.map(id => [id, labels[lang][id], [other[id], labels.ru[id + 'Search'], labels.en[id + 'Search']].join(' ')]);
  }
  function status(lang, overview, failed) {
    const el = $('pOnline');
    if (!el) return;
    const d = labels[lang];
    const count = overview?.online;
    const text = failed ? d.offline : Number.isFinite(count) ? d.online + ' ' + count : overview ? d.connected : '';
    if (el.textContent !== text) el.textContent = text;
    el.classList.toggle('pl-disconnected', !!failed);
  }
  function setupLayout(d) {
    const picker = $('pLayout');
    if (!picker) return;
    const root = document.documentElement;
    const apply = name => {
      const selected = layouts.includes(name) ? name : layouts[0];
      root.dataset.layout = selected;
      $('pLayoutIcon').replaceChildren(glyph(selected, 17));
      picker.value = selected;
      picker.title = d.layout + ' · ' + d[selected];
    };
    if (picker.lang !== root.lang) {
      picker.lang = root.lang;
      picker.setAttribute('aria-label', d.layout);
      picker.replaceChildren(...layouts.map(name => {
        const option = node('option', '', d[name]);
        option.value = name;
        return option;
      }));
    }
    apply(root.dataset.layout);
    picker.onchange = () => {
      apply(picker.value);
      bsStorage.set(key, picker.value);
    };
  }
  function render({ lang, active, go, overview, failed }) {
    const d = labels[lang];
    const tabs = $('pTabs');
    const control = $('pSections');
    const selected = secondary.includes(active) ? 'more' : active;
    tabs.dataset.active = active;
    setupLayout(d);
    status(lang, overview, failed);
    tabs.setAttribute('aria-label', d.sections);
    if (control) {
      const show = open => {
        if (!open && tabs.contains(document.activeElement)) control.focus({ preventScroll: true });
        control.setAttribute('aria-expanded', String(open));
      };
      control.replaceChildren(glyph('menu', 17), node('span', '', d.sections + ' · ' + d[active]));
      control.onclick = () => show(control.getAttribute('aria-expanded') !== 'true');
      tabs.onkeydown = e => {
        if (e.key === 'Escape' && control.offsetWidth) { e.preventDefault(); show(false); }
      };
      if (control.offsetWidth) show(false);
    }
    for (const id of primary) {
      let entry = tabs.querySelector('[data-ptab="' + id + '"]');
      if (!entry) {
        entry = button('', 'pl-tab', () => go(id));
        entry.dataset.ptab = id;
        tabs.append(entry);
      }
      if (entry.lang !== lang) {
        entry.lang = lang;
        entry.replaceChildren(glyph(id, 18), node('span', '', d[id]));
      }
      entry.classList.toggle('active', id === selected);
      if (id === selected) entry.setAttribute('aria-current', 'page');
      else entry.removeAttribute('aria-current');
    }
  }
  function directory(host, lang, go) {
    const d = labels[lang];
    host.replaceChildren(node('div', 'pl-page-head', node('h2', '', d.directory)),
      node('div', 'pl-directory', ...['mirage', 'uniques', ...secondary].map(id => {
        const target = button('', 'pl-shortcut', () => go(id));
        target.dataset.ptab = id;
        target.append(glyph(id, 24), node('span', '', d[id]), glyph('arrow', 18));
        return target;
      })));
  }
  return Object.freeze({ labels, primary, secondary, extra, search, render, status, directory });
})();
