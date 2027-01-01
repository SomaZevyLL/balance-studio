// Small shared primitives; no state or API shadowing.
(() => {
  'use strict';
  const root = document.documentElement;
  const main = document.querySelector('body > main');
  const words = {
    ru: { skip: 'Перейти к содержимому', actions: 'Действия', more: 'Подробнее', search: 'Поиск', filters: 'Цвет и тип камня', help: 'Как это работает' },
    en: { skip: 'Skip to content', actions: 'Actions', more: 'Details', search: 'Search', filters: 'Gem colour and type', help: 'How it works' }
  };
  const t = () => words[root.lang] || words.ru;
  function node(tag, cls, ...children) {
    const el = document.createElement(tag);
    if (cls) el.className = cls;
    el.append(...children.filter(v => v !== null && v !== undefined && v !== false));
    return el;
  }
  function button(text, cls, action) {
    const el = node('button', cls, text);
    el.type = 'button';
    el.addEventListener('click', action);
    return el;
  }
  function disclosure(label, children, cls) {
    const el = node('details', cls, node('summary', '', label), ...children);
    el.addEventListener('keydown', e => {
      if (el.open && e.key === 'Escape') {
        el.open = false;
        el.firstElementChild.focus();
        e.stopPropagation();
      }
    });
    return el;
  }
  const destination = main || document.querySelector('.portal-shell > #pContent');
  if (destination) {
    destination.tabIndex = -1;
    const skip = button(t().skip, 'bs-skip', () => destination.focus());
    document.body.prepend(skip);
    new MutationObserver(() => { skip.textContent = t().skip; })
      .observe(root, { attributes: true, attributeFilter: ['lang'] });
  }
  if (main) {
    window.bsViewport = main;
    const names = {
      tagFilter: ['Теги камней', 'Gem tags'], gChanceSort: ['Сортировка весов', 'Weight order'],
      cBulkKind: ['Категория для массового изменения', 'Bulk edit category'], cBulkKindTier: ['Тир категории', 'Category tier'],
      cBulkTag: ['Тег для массового изменения', 'Bulk edit tag'], cBulkTagTier: ['Тир тега', 'Tag tier'],
      cCatScope: ['Источник косметики', 'Cosmetic source'], cCatTier: ['Тир косметики', 'Cosmetic tier'],
      cCatShopTag: ['Тег магазина', 'Shop tag'], cCatKind: ['Тип косметики', 'Cosmetic type'],
      aFirewallMode: ['Правило доступа', 'Access policy']
    };
    const labels = [];
    function fold(targets, key) {
      if (!targets.length || targets.some(el => !el)) return;
      const insert = document.createComment(key);
      targets[0].before(insert);
      const group = disclosure(t()[key], targets, 'bs-field-details');
      labels.push([group.firstElementChild, key]);
      insert.replaceWith(group);
    }
    fold(['colourFilters', 'catFilters'].map(id => document.getElementById(id)), 'filters');
    main.querySelectorAll('#panelMirage .bs-page-header .bs-page-sub, #panelMirage .mr-card > p.bs-page-sub')
      .forEach(el => fold([el], 'help'));
    const nameFields = () => {
      for (const [item, key] of labels) item.textContent = t()[key];
      for (const [id, titles] of Object.entries(names))
        document.getElementById(id)?.setAttribute('aria-label', titles[root.lang === 'ru' ? 0 : 1]);
    };
    nameFields();
    new MutationObserver(nameFields).observe(root, { attributes: true, attributeFilter: ['lang'] });
    const navs = main.querySelectorAll(':scope > section[data-page] > .route-nav');
    const measure = () => {
      const h = Array.from(navs).find(el => el.offsetHeight)?.offsetHeight || 0;
      root.style.setProperty('--bs-subnav-h', h + 'px');
    };
    const observer = new ResizeObserver(measure);
    navs.forEach(el => observer.observe(el));
    measure();
  }
  window.bsUI = Object.freeze({ node, button, disclosure });
})();
