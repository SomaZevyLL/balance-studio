// Shared read-only rendering for the admin and public recap projections.
const DR_VIEW_I18N = {
  ru: {
    groups: { debuff: 'Дебаффы и состояния', curse: 'Проклятия и метки', flask: 'Флаконы', defence: 'Защитные эффекты',
      aura: 'Ауры и баффы', charge: 'Заряды и накопления', golem: 'Големы и приспешники', other: 'Прочие' },
    untracked: 'Неотслеженный летальный урон', estimateTag: 'Оценка', last: 'Последний противник',
    absent: 'Ядро не прислало событие удара. Потеря HP/ES оценена по последнему живому снимку и не входит в сумму за окно.',
    caps: 'Максимум ниже 75%', maxMod: 'Максимум сопротивлений игрока', expand: 'Раскрыть тики', fold: 'Свернуть тики',
    effects: 'Эффекты персонажа', map: 'Моды зоны', affixes: 'Аффиксы убийцы', buffs: 'Эффекты убийцы',
    incoming: 'Входящий', taken: 'После защит', lost: 'Потеряно HP/ES', before: 'до тика',
    dot: 'DoT — сумма после защит. HP/ES показаны до последнего тика. Входящий урон и точные потери от DoT неизвестны.',
    earlier: n => 'Показать ранние события (ещё ' + n + ')', collapse: 'Скрыть ранние события',
    seconds: ' с', fatal: 'Финал', total: 'Всего', window: 'За окно', missing: 'Это значение не было записано.',
    stone: 'Stone — эффект стойки песка (Flesh and Stone / sand_armour).',
    stonePill: 'Stone (Стойка песка)',
    newer: 'Новее', older: 'Старее', page: 'Страница', matches: 'Найдено',
    detailSpan: 'Лента', observed: 'От первого события', evicted: 'Вытеснено из ленты',
    unknownSpan: 'В этой записи полнота окна неизвестна.', copy: 'Мираж', wish: 'Желание',
    sigil: 'Сигил', reward: 'Награды', monsterHp: 'HP врага', damage: 'Увеличение урона', speed: 'Скорость атак и чар',
    mixed: 'За окно суммируются потери HP/ES от ударов и урон DoT после защит.',
    legacy: 'В старой записи нет разбивки по этапам. Сохранённый урон мог включать блок и поглощение.',
    saved: 'Записано', block: 'Блок', crit: 'Крит', self: 'Самоурон', reflectBadge: 'Отражение', mechanic: 'Механика', mana: 'Мана', life: 'Здоровье',
    lowLife: 'Мало здоровья', lowMana: 'Мало маны', shield: 'Энерг. щит', ward: 'Барьер',
    armour: 'Броня', estimate: 'оценка снижения физ. урона', evasion: 'Уклонение', blocks: 'Блок атак / чар',
    suppress: 'Подавление чар', effect: 'эффект', fort: 'Укрепление', charges: 'Заряды E / F / P',
    chargeHint: 'Выносливость / Ярость / Энергия', over: 'сверх капа', under: 'до капа',
    more: 'Ещё', empty: 'Нет данных', type: 'Урон после защит по типам', unknown: 'Неизвестный монстр',
    reflected: 'Самоурон / Отражение / Механики', attack: 'Обычная атака'
  },
  en: {
    groups: { debuff: 'Debuffs and ailments', curse: 'Curses and marks', flask: 'Flasks', defence: 'Defensive effects',
      aura: 'Auras and buffs', charge: 'Charges and stacks', golem: 'Golems and minions', other: 'Other' },
    untracked: 'Untracked lethal damage', estimateTag: 'Estimate', last: 'Last attacker',
    absent: 'The server sent no hit event. Estimated HP/ES loss uses the last live snapshot and is excluded from the window total.',
    caps: 'Maximum below 75%', maxMod: 'Player maximum resistances', expand: 'Show ticks', fold: 'Hide ticks',
    effects: 'Character effects', map: 'Area modifiers', affixes: 'Killer affixes', buffs: 'Killer effects',
    incoming: 'Incoming', taken: 'After mitigation', lost: 'HP/ES lost', before: 'pre-tick',
    dot: 'DoT is the sum after mitigation. HP/ES are shown before the last tick. Incoming DoT and exact HP/ES loss are unknown.',
    earlier: n => 'Show earlier events (' + n + ' more)', collapse: 'Hide earlier events',
    seconds: 's', fatal: 'Final', total: 'Total', window: 'Window', missing: 'This value was not recorded.',
    stone: 'Stone is a Sand Stance defensive effect (Flesh and Stone / sand_armour).',
    stonePill: 'Stone (Sand Stance)',
    newer: 'Newer', older: 'Older', page: 'Page', matches: 'Matches',
    detailSpan: 'Timeline', observed: 'Since first event', evicted: 'Rows evicted from timeline',
    unknownSpan: 'Window coverage is unknown for this entry.', copy: 'Mirage', wish: 'Wish',
    sigil: 'Sigil', reward: 'Rewards', monsterHp: 'Monster HP', damage: 'Increased damage', speed: 'Attack and cast speed',
    mixed: 'Window damage includes HP/ES lost to hits and DoT after mitigation.',
    legacy: 'This older record lacks damage stages. Recorded damage may include blocked and absorbed amounts.',
    saved: 'Recorded', block: 'Block', crit: 'Crit', self: 'Self', reflectBadge: 'Reflect', mechanic: 'Mechanic', mana: 'Mana', life: 'Life',
    lowLife: 'Low Life', lowMana: 'Low Mana', shield: 'Energy shield', ward: 'Ward',
    armour: 'Armour', estimate: 'estimated physical reduction', evasion: 'Evasion', blocks: 'Attack / spell block',
    suppress: 'Spell suppression', effect: 'effect', fort: 'Fortification', charges: 'Charges E / F / P',
    chargeHint: 'Endurance / Frenzy / Power', over: 'overcap', under: 'below cap',
    more: 'More', empty: 'No data', type: 'Damage after mitigation by type', unknown: 'Unknown monster',
    reflected: 'Self-damage / Reflect / Mechanics', attack: 'Default attack'
  }
};

const deathRecapView = (() => {
  function node(tag, cls, text, props) {
    const el = document.createElement(tag);
    if (cls) el.className = cls;
    if (text != null) el.textContent = String(text);
    if (props) Object.assign(el, props);
    return el;
  }
  const div = (cls, ...children) => {
    const el = node('div', cls);
    el.append(...children);
    return el;
  };
  const span = (cls, text) => node('span', cls, text);
  const block = (title, ...children) => div('dr-detail-block', node('div', 'dr-block-title', title), ...children);
  function leagues(select, values, title, current) {
    select.replaceChildren(...['', ...values].map(value => node('option', '', value || title, { value })));
    select.value = current;
  }

  function pager(lang, page, load) {
    const d = DR_VIEW_I18N[lang];
    const bar = div('df-toolbar dr-pager');
    if (!page.next && page.path.length < 2) return document.createDocumentFragment();
    const prev = node('button', 'btn sm', d.newer, { type: 'button', disabled: page.path.length < 2 });
    const next = node('button', 'btn sm', d.older, { type: 'button', disabled: !page.next });
    const go = async path => {
      prev.disabled = next.disabled = true;
      try { await load(false, path); }
      finally { prev.disabled = page.path.length < 2; next.disabled = !page.next; }
    };
    prev.onclick = () => go(page.path.slice(0, -1));
    next.onclick = () => go(page.path.concat(page.next));
    bar.append(prev, span('dr-muted', d.page + ' ' + page.path.length + ' · ' + d.matches + ' ' + page.matches), next);
    return bar;
  }

  function list(entries, expanded, lang, t, time, guest = false) {
    const d = DR_VIEW_I18N[lang];
    const fmt = new Intl.NumberFormat(lang === 'ru' ? 'ru-RU' : 'en-US');
    const num = v => v == null ? '—' : fmt.format(v);
    const pct = v => v == null ? '—' : num(v) + '%';
    function name(value) {
      if (value === 'Untracked lethal damage') return d.untracked;
      if (value === 'Unknown Monster') return d.unknown;
      if (value === 'Self-damage / Reflect / Mechanics') return d.reflected;
      if (lang !== 'ru' || !value?.includes('DoT')) return value;
      return value.replace('Physical DoT', 'Физический DoT').replace('Fire DoT', 'Огненный DoT')
        .replace('Cold DoT', 'Холодный DoT').replace('Lightning DoT', 'Электрический DoT').replace('Chaos DoT', 'DoT хаосом')
        .replace('Reflected Ignite (', 'Отражённый поджог (').replace('Reflected Bleed (', 'Отражённое кровотечение (')
        .replace('Reflected Poison (', 'Отражённый яд (').replace(' reflected,', ' отраж.,')
        .replace('Ignite (', 'Поджог (').replace('Poison (', 'Яд (').replace('Bleed (', 'Кровотечение (')
        .replace('Corrupted Blood (', 'Осквернённая кровь (').replace('Burning Ground (', 'Горящая земля (')
        .replace('Righteous Fire (', 'Праведный огонь (').replace('Chaos Ground (', 'Осквернённая земля (');
    }
    function cleanSkillText(raw) {
      if (!raw) return raw;
      return String(raw)
        .replace(/^(?:MPS|EGS|GSS|GS|GA|GAS|EAS|EAP|MPW|GEA)(?=[A-Z])/, '')
        .replace(/Tantacle/gi, 'Tentacle')
        .replace(/Projecitles/gi, 'Projectiles')
        .trim();
    }
    const skill = v => lang === 'ru' && v.skillNameRu || (v.skillName === 'Default Attack' ? d.attack : cleanSkillText(v.skillName));
    const types = [['physical', 'phys', t.dmgPhys], ['fire', 'fire', t.dmgFire], ['cold', 'cold', t.dmgCold],
      ['lightning', 'light', t.dmgLight], ['chaos', 'chaos', t.dmgChaos]];

    function defences(f) {
      const grid = div('dr-def-grid');
      function tile(label, value, note, warn) {
        const el = div('dr-stat' + (warn ? ' is-low' : ''), span('', label), node('strong', '', value));
        if (note) el.append(node('small', '', note));
        grid.append(el);
        return el;
      }
      for (const [key, , label] of types.slice(1)) {
        const res = f[key];
        if (!res) continue;
        const gap = res.cap - res.effective;
        tile(label, pct(res.effective) + ' / ' + pct(res.cap),
          (gap > 0 ? pct(gap) + ' ' + d.under : '+' + pct(res.overcap) + ' ' + d.over)
            + (res.cap < 75 ? ' · ' + d.caps : ''), gap > 0 || res.cap < 75);
      }
      const pool = (label, val, max, low) => tile(label, num(val) + ' / ' + num(max), low, !!low);
      pool(d.life, f.life, f.maxLife, f.lowLife && d.lowLife);
      pool(d.shield, f.es, f.maxEs);
      pool(d.mana, f.mana, f.maxMana, f.lowMana && d.lowMana);
      pool(d.ward, f.ward, f.maxWard);
      tile(d.armour, num(f.armour), f.armourPdrEstimate != null && pct(f.armourPdrEstimate) + ' · ' + d.estimate);
      tile(d.evasion, num(f.evasion));
      tile(d.blocks, pct(f.attackBlock) + ' / ' + pct(f.spellBlock));
      tile(d.suppress, pct(f.spellSuppression), f.spellSuppressionEffect != null && d.effect + ' ' + pct(f.spellSuppressionEffect));
      tile(d.fort, num(f.fortification));
      tile(d.charges, [f.endurance, f.frenzy, f.power].map(num).join(' / ')).title = d.chargeHint;
      return block(t.defencesTitle, grid);
    }

    function pills(items) {
      return div('dr-pills', ...items.map(item => {
        const isSand = item && typeof item === 'object' && item.id === 'sand_armour';
        const label = isSand ? d.stonePill : (item.name || item);
        return node('span', 'dr-pill', label, { title: isSand ? d.stone : item.id || '' });
      }));
    }
    function groups(title, items) {
      const rows = block(title);
      for (const [key, label] of Object.entries(d.groups)) {
        const values = items.filter(item => (Object.hasOwn(d.groups, item.group) ? item.group : 'other') === key);
        if (values.length) rows.append(div('dr-group dr-group-' + key, span('dr-group-label', label), pills(values)));
      }
      return rows;
    }
    function breakdown(b, legacy) {
      const bar = div('dr-bar'), legend = div('dr-legend');
      for (const [key, cls, label] of types) {
        if (!b[key]) continue;
        const part = node('span', 'dr-bar-seg dr-seg-' + cls);
        part.style.width = b[key + 'Pct'] + '%';
        bar.append(part);
        legend.append(span('dr-c-' + cls, label + ' ' + num(b[key]) + ' · ' + pct(b[key + 'Pct'])));
      }
      return block((legacy ? t.breakdownTitle : d.type) + ' · ' + d.total + ' ' + num(b.total), bar, legend);
    }
    function timeline(events, legacy, killer) {
      const rows = [];
      for (let i = 0; i < events.length;) {
        const n = Math.min(events[i].dotRunLength || 1, events.length - i);
        rows.push({ index: i, count: n });
        i += n;
      }
      const cutoff = Math.max(0, rows.length - 10);
      const expandedRuns = new Set();
      const lethal = events.findLastIndex(v => v.source === killer.name && v.damage === killer.damage
        && (v.kind === 'hit' ? killer.sourceKind === 'monster' : v.kind === killer.sourceKind));
      const finalIndex = lethal < 0 ? events.length - 1 : lethal;
      const stage = (value, cls = '') => node('td', cls, num(value), value == null ? { title: d.missing } : null);
      const table = node('table', 'dr-tl-table');
      const head = table.createTHead().insertRow();
      for (const title of [t.thTime, t.thKind, t.thSource, d.incoming, d.taken, legacy ? d.saved : d.lost, t.thVitals])
        head.append(node('th', '', title, { scope: 'col' }));
      const result = block(t.timelineTitle + ' · ' + events.length);
      result.classList.add('dr-timeline');
      function render(showAll) {
        const body = node('tbody');
        function addRow(v, i, group) {
          const row = body.insertRow();
          const dot = v.kind === 'dot';
          const missing = v.kind === 'untracked';
          const badge = missing ? d.estimateTag : v.blocked ? d.block : dot ? t.kindDot
            : v.kind === 'self' ? (v.attackStyle === 'Reflect' ? d.reflectBadge
              : v.attackStyle === 'Mechanic' ? d.mechanic : d.self) : t.kindHit;
          const kinds = div('dr-kinds', span('dr-kind-badge' + (dot ? ' dr-kind-dot' : v.blocked ? ' dr-kind-block' : ''), badge));
          if (v.crit) kinds.append(span('dr-tag dr-tag-crit', d.crit));
          if (v.ticks > 1) kinds.append(span('dr-muted', t.ticksSuffix(v.ticks)));
          const source = node('td', 'dr-event-source', name(v.source));
          if (skill(v)) source.append(node('small', '', skill(v)));
          if (v.lastAttacker) source.append(node('small', '', d.last + ' · ' + name(v.lastAttacker)));
          if (group) {
            const open = expandedRuns.has(i);
            const toggle = node('button', 'dr-run-toggle', open ? d.fold : d.expand, { type: 'button' });
            toggle.setAttribute('aria-expanded', String(open));
            toggle.onclick = () => {
              if (open) expandedRuns.delete(i);
              else expandedRuns.add(i);
              render(showAll);
              table.querySelector('[data-run="' + i + '"]').focus({ preventScroll: true });
            };
            toggle.dataset.run = i;
            source.append(toggle);
          }
          const vitals = node('td', '', num(v.lifeAfter) + ' / ' + num(v.esAfter));
          if (v.preTick) vitals.append(node('small', 'dr-pre', d.before));
          const seconds = Math.round(v.offsetSeconds * 100) / 100;
          const typeCell = node('td');
          typeCell.append(kinds);
          const time = node('td', 'dr-time-cell', seconds.toFixed(2) + d.seconds);
          if (group) time.prepend(node('small', '', events[i].offsetSeconds.toFixed(2) + d.seconds + ' …'));
          row.append(time, typeCell, source);
          if (dot) {
            row.append(stage(null), stage(v.taken, 'dr-dot-amount'), stage(v.taken == null ? v.damage : null));
          } else if (missing) {
            row.append(stage(null), stage(null), node('td', 'dr-loss', '≈' + num(v.damage), { title: d.absent }));
          } else {
            row.append(stage(v.incoming), stage(v.taken), stage(v.damage, 'dr-loss' + (v.damage === 0 ? ' is-zero' : '')));
          }
          row.append(vitals);
          if (i === finalIndex) {
            row.className = 'dr-fatal';
            kinds.append(span('dr-tag dr-final-label', d.fatal));
          }
        }
        for (const { index, count } of rows.slice(showAll ? 0 : cutoff)) {
          if (count > 1) {
            const group = events.slice(index, index + count);
            const ticks = group.reduce((sum, v) => sum + v.ticks, 0);
            const damage = group.reduce((sum, v) => sum + (v.taken ?? v.damage), 0);
            addRow({ ...group.at(-1), ticks, damage, taken: group.every(v => v.taken != null) ? damage : null }, index, true);
            if (!expandedRuns.has(index)) continue;
          }
          for (let j = index; j < index + count; j++) addRow(events[j], j, false);
        }
        if (table.tBodies.length) table.tBodies[0].replaceWith(body);
        else table.append(body);
      }
      if (cutoff) {
        const button = node('button', 'btn sm dr-earlier', d.earlier(cutoff), { type: 'button' });
        button.setAttribute('aria-expanded', 'false');
        button.onclick = () => {
          const showAll = button.getAttribute('aria-expanded') !== 'true';
          button.textContent = showAll ? d.collapse : d.earlier(cutoff);
          button.setAttribute('aria-expanded', String(showAll));
          render(showAll);
        };
        result.firstChild.classList.add('dr-timeline-title');
        result.firstChild.append(button);
      }
      render(false);
      result.append(div('dr-tl-wrap', table));
      if (killer.sourceKind === 'untracked') result.append(span('dr-estimate-note', d.absent));
      if (legacy) result.append(span('dr-muted', d.legacy));
      if (events.some(v => v.preTick)) result.append(span('dr-muted', d.dot));
      return result;
    }
    function proDetail(pro) {
      const labels = t.pro;
      const box = block(labels.title + ' · ' + labels.burst + ' ' + num(pro.burstSeconds) + d.seconds);
      const table = node('table', 'dr-tl-table');
      const header = table.createTHead().insertRow();
      for (const label of [labels.type, d.incoming, labels.paid, labels.saved, 'DoT']) {
        header.append(node('th', '', label, { scope: 'col' }));
      }
      const body = table.createTBody();
      for (const [key, cls, label] of [...types, ['total', '', d.total]]) {
        const row = body.insertRow();
        row.append(node('th', cls ? 'dr-c-' + cls : '', label, { scope: 'row' }));
        for (const values of [pro.incoming, pro.taken, pro.mitigated, pro.dot]) {
          row.append(node('td', 'dr-mono', num(values[key])));
        }
      }
      box.append(div('dr-tl-wrap', table));
      if (pro.unknown) box.append(span('dr-muted', labels.unknown + ' · ' + num(pro.unknown)));
      if (pro.topAttackers?.length) {
        box.append(block(labels.sources, pills(pro.topAttackers.map(a => name(a.source) + ' ×' + num(a.hits) + ' · ' + num(a.damage)))));
      }
      const a = pro.ailments;
      if (a) {
        const active = [];
        if (a.scorch) active.push(labels.scorch + ' ' + pct(a.scorch));
        if (a.brittle) active.push(labels.brittle + ' +' + pct(a.brittle / 100));
        if (a.sap) active.push(labels.sap + ' ' + pct(a.sap));
        if (a.blind) active.push(labels.blind + ' ' + pct(a.blindPenalty));
        if (a.decay) active.push(labels.decay);
        if (a.ignite) active.push(labels.ignite + ' ' + num(a.igniteMagnitude));
        if (a.bleed) active.push(labels.bleed + ' ' + num(a.bleedDps) + ' ' + labels.dps);
        if (a.poisons) active.push(labels.poison + ' ×' + num(a.poisons) + ' · ' + num(a.poisonDps) + ' ' + labels.dps);
        if (a.corruptedBlood) active.push(labels.blood + ' ×' + num(a.corruptedBlood) + ' · ' + num(a.corruptedBloodDps) + ' ' + labels.dps);
        active.push(...(a.debuffs || []));
        if (active.length) box.append(block(labels.live, pills(active)));
      }
      return box;
    }
    function detail(e) {
      const kb = e.killingBlow;
      const legacy = e.timeline.some(v => v.kind !== 'self' && v.kind !== 'untracked' && v.taken == null);
      const out = div('dr-detail');
      if (!guest && e.pro) out.append(proDetail(e.pro));
      if (e.breakdown?.total) out.append(breakdown(e.breakdown, legacy));
      const coverage = e.observedSeconds == null ? d.unknownSpan : [
        d.window + ' ' + num(e.windowSeconds) + d.seconds, d.observed + ' ' + num(e.observedSeconds) + d.seconds,
        d.detailSpan + ' ' + num(e.detailSeconds) + d.seconds, d.evicted + ' ' + num(e.evictedEvents)
      ].join(' · ');
      const spanNote = node('div', e.truncated ? 'studio-notice warning' : 'dr-muted', coverage);
      const compact = guest && window.bsUI;
      const fold = (label, child) => compact ? window.bsUI.disclosure(label, [child], 'dr-fold') : child;
      const defence = defences(e.defences);
      if (compact) defence.firstChild.remove();
      const grid = div('dr-detail-grid', fold(t.defencesTitle, defence));
      const context = div('dr-context');
      const m = e.modifiers;
      const factors = [];
      if (e.wishId) factors.push(d.wish + ' ' + e.wishId);
      if (m?.sigil) factors.push(d.sigil + ' ' + m.sigil + (m.effectiveSigil && m.sigil !== m.effectiveSigil ? ' → ' + m.effectiveSigil : '')
        + (m.sigilEffect == null ? '' : ' ×' + num(m.sigilEffect)));
      if (m?.reward != null) factors.push(d.reward + ' ×' + num(m.reward));
      if (m?.monsterMaxLife != null) factors.push(d.monsterHp + ' ' + num(m.monsterMaxLife) + (m.monsterHp == null ? '' : ' ×' + num(m.monsterHp)));
      if (m?.damagePlusPct != null) factors.push(d.damage + ' ' + pct(m.damagePlusPct));
      if (m?.attackCastSpeedPct != null) factors.push(d.speed + ' ' + pct(m.attackCastSpeedPct));
      if (factors.length) context.append(block(e.isMirage ? d.copy : d.last, pills(factors)));
      if (e.mapMods?.length) {
        const mods = e.mapMods
          .filter(mod => !/^(?:Hidden Monster |Monstrous Treasure No Monsters|Player Lose No Experience On Death|Extra Content Weighting)/i.test(String(mod || '')))
          .map(mod => {
            let s = String(mod || '')
              .replace(/Projecitles/gi, 'Projectiles')
              .replace(/Primordial Alter /gi, 'Primordial Altar ')
              .replace(/Player Has Level X /gi, 'Players are cursed with ')
              .replace('Additional Player Maximum Resistances', d.maxMod);
            if (lang === 'ru') {
              s = s
                .replace(/^Pack Size\b/i, 'Размер групп монстров')
                .replace(/^Item Drop Quantity\b/i, 'Количество предметов')
                .replace(/^Item Drop Rarity\b/i, 'Редкость предметов')
                .replace(/^Monsters Additional Number Of Projectiles\b/i, 'Доп. снаряды монстров')
                .replace(/^Monsters Chance To Inflict Status Ailments\b/i, 'Шанс состояний у монстров')
                .replace(/^Monsters Are Hexproof\b/i, 'Монстры невосприимчивы к проклятиям')
                .replace(/^Player Cooldown Speed Final\b/i, 'Скорость перезарядки игрока')
                .replace(/^Players are cursed with Enfeeble\b/i, 'Игроки прокляты Слабостью (Enfeeble)')
                .replace(/^Players are cursed with Vulnerability\b/i, 'Игроки прокляты Уязвимостью (Vulnerability)')
                .replace(/^Players are cursed with Elemental Weakness\b/i, 'Игроки прокляты Уязвимостью к стихиям')
                .replace(/^Players are cursed with Temporal Chains\b/i, 'Игроки прокляты Путами времени');
            }
            return s;
          });
        if (mods.length) context.append(div('dr-map', block(d.map + ' · ' + mods.length, pills(mods))));
      }
      if (e.effects?.length) context.append(groups(d.effects, e.effects));
      else if (e.effects || !guest) context.append(block(d.effects, span('dr-muted', d.empty)));
      if (kb.mods?.length) context.append(block(d.affixes, pills(kb.mods)));
      if (kb.effects?.length) context.append(groups(d.buffs, kb.effects));
      if (context.childElementCount) grid.append(fold(d.effects + ' · ' + d.map, context));
      out.append(e.timeline.length ? timeline(e.timeline, legacy, kb) : span('dr-muted', d.empty), fold(d.detailSpan + ' · ' + d.observed, spanNote), grid);
      return out;
    }

    const result = div('dr-list');
    for (const e of entries) {
      const kb = e.killingBlow;
      const tags = span('dr-tags');
      if (e.isMirage) tags.append(span('dr-tag', d.copy));
      if (e.truncated) tags.append(span('dr-tag', d.evicted + ' ' + num(e.evictedEvents)));
      if (e.hardcore) tags.append(span('dr-tag dr-tag-hc', t.hcBadge));
      if (kb.crit) tags.append(span('dr-tag dr-tag-crit', d.crit));
      if (e.shadowBanned) tags.append(span('dr-tag dr-tag-shadow', t.shadowBannedBadge));
      const char = node('strong', 'dr-char', e.character);
      if (e.account) char.append(span('dr-acc', ' (' + e.account + ')'));
      const top = div('dr-card-top', char, span('dr-muted', e.className + ' · ' + t.lvlShort(e.characterLevel)), tags);
      const killer = span('dr-killer', t.killingBlow + ' · ');
      killer.append(node('strong', '', name(kb.name)));
      if (kb.sourceKind === 'untracked') killer.append(' · ≈' + num(kb.damage) + ' HP/ES');
      if (kb.rarity) killer.append(span('dr-tag dr-rar-' + kb.rarity.toLowerCase(), t.rarities[kb.rarity] || kb.rarity));
      if (skill(kb)) killer.append(' — ' + skill(kb));
      const meta = div('dr-card-meta', killer, span('', e.areaName + ' (' + t.areaLvlShort(e.areaLevel) + ')'),
        span('', e.league), node('span', 'dr-mono', d.window + ' · ' + t.totalDmgLbl(num(e.totalDamageTaken)), { title: d.mixed }));
      const stamp = node('span', 'dr-time', time(e.timestampUtc, lang), { title: e.timestampUtc });
      const right = div('dr-card-right', stamp);
      const head = div('dr-card-head', div('dr-card-main', top, meta), right);
      const card = div('dr-card' + (e.shadowBanned ? ' is-shadow' : ''), head);
      if (e.timeline && e.defences) {
        const button = node('button', 'btn sm', null, { type: 'button' });
        head.dataset[guest ? 'drpToggle' : 'drToggle'] = e.id;
        right.append(button);
        function toggle(open) {
          card.classList.toggle('is-open', open);
          button.textContent = t.detailsToggle(open);
          button.setAttribute('aria-expanded', String(open));
          if (open) card.append(detail(e));
          else card.querySelector('.dr-detail')?.remove();
        }
        head.onclick = () => {
          if (expanded.has(e.id)) expanded.delete(e.id);
          else expanded.add(e.id);
          toggle(expanded.has(e.id));
          const final = card.querySelector('.dr-fatal');
          if (final && final.getBoundingClientRect().bottom > window.innerHeight)
            final.scrollIntoView({ block: 'nearest', behavior: 'instant' });
        };
        toggle(expanded.has(e.id));
      } else head.classList.add('is-summary');
      result.append(card);
    }
    return result;
  }
  return { node, div, span, leagues, list, pager };
})();
