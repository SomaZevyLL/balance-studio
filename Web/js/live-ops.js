'use strict';

window.bsLiveOps = function (root, language, request, signal) {
  const t = (ru, en) => language === 'ru' ? ru : en;
  const make = (parent, tag, text = '', cls = '') => {
    const node = document.createElement(tag);
    if (cls) node.className = cls;
    node.textContent = text;
    parent.append(node);
    return node;
  };
  const panel = document.createElement('details');
  panel.className = 'bs-ops';
  root.firstElementChild.after(panel);
  const title = make(panel, 'summary', t('Диагностика сервера', 'Live Server Ops'));
  const toolbar = make(panel, 'div', '', 'bs-ops-actions');
  const refresh = make(toolbar, 'button', t('Обновить', 'Refresh'), 'btn-sm');
  const toggle = make(toolbar, 'button', '', 'btn-sm');
  toggle.type = refresh.type = 'button';
  toggle.hidden = true;
  const status = make(toolbar, 'span');
  status.setAttribute('role', 'status');
  const grid = make(panel, 'div', '', 'bs-ops-grid');
  make(panel, 'small', t('Снимок по запросу. Профилировщик считает только коды пакетов до остановки или выгрузки мода.',
    'On-demand snapshot. Only opcodes are counted until the profiler stops or the mod unloads.'));
  let running = false;
  const categories = {
    gameplay: t('Игра','Gameplay'), combat: t('Бой','Combat'), quest: t('Задания','Quests'),
    ui: t('Интерфейс','UI'), crash: t('Сбои','Crashes'), other: t('Другое','Other')
  };
  const states = { Draft: t('Черновик','Draft'), Reported: t('Отправлено','Reported'),
    Failed: t('Ошибка','Failed'), unknown: t('Неизвестно','Unknown') };
  function column(caption, rows) {
    const box = make(grid, 'div');
    make(box, 'strong', caption);
    if (!rows?.length) make(box, 'p', rows ? t('Нет записей','No records') : t('Недоступно','Unavailable'));
    else for (const [key, count] of rows) {
      const row = make(box, 'div');
      make(row, 'span', key);
      make(row, 'b', String(count));
    }
  }
  async function read(action) {
    if (refresh.disabled) return;
    refresh.disabled = toggle.disabled = true;
    status.textContent = t('Загрузка…', 'Loading…');
    const res = await request('/api/admin/ops' + action, action
      ? { method:'POST', headers:{'X-BS-Ops':'1'}, silentError:true }
      : { cache:'no-store', signal, silentError:true });
    if (!panel.isConnected || signal?.aborted) return;
    refresh.disabled = toggle.disabled = false;
    grid.replaceChildren();
    if (!res.ok) {
      status.textContent = res.status === 403 ? t('Только на сервере', 'Local access only')
        : t('Не удалось получить состояние. Обновите снимок.', 'State unavailable. Refresh the snapshot.');
      toggle.hidden = true;
      return;
    }
    const { overview, enabled, opcodes } = res.data;
    running = enabled;
    title.dataset.profiling = String(enabled);
    toggle.hidden = false;
    toggle.textContent = enabled ? t('Остановить профилировщик','Stop profiler') : t('Включить профилировщик','Start profiler');
    toggle.setAttribute('aria-pressed', String(enabled));
    status.textContent = (enabled ? t('Идёт подсчёт', 'Counting') : t('Выключено', 'Off'))
      + ' · ' + t('Активных модов', 'Active mods') + ' ' + (overview.activeMods ?? '—');
    column(t('Области · экземпляры', 'Areas · instances'), overview.areas.map(a => [a.area, a.instances]));
    column(t('Исходящие пакеты · топ 32', 'Outgoing packets · top 32'),
      opcodes.map(o => ['0x' + o.opcode.toString(16).toUpperCase().padStart(4, '0'), o.count]));
    column(t('Последние 20 отчётов /bug','Last 20 /bug reports'),
      overview.reports?.map(r => [categories[r.category] + ' · ' + states[r.status], r.count]));
  }
  refresh.onclick = () => read('');
  toggle.onclick = () => read(running ? '/stop' : '/start');
  panel.ontoggle = () => { if (panel.open) read(''); };
};
