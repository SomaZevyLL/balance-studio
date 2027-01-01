// Read-only simulation. Results and parameters stay in this tab for the current session.
const lootGenerator = (() => {
  const labels = {
    title: ['Генератор лута', 'Loot Generator'],
    intro: ['Пробная серия на сервере. Предметы не выдаются, настройки и прогресс не меняются.', 'Server simulation. No rewards are granted, and settings and progress stay untouched.'],
    useDraft: ['Учитывать черновики', 'Include drafts'],
    parameters: ['Параметры серии', 'Simulation settings'],
    source: ['Источник', 'Source'], boss: ['Таблица наград босса', 'Boss reward table'],
    rolls: ['Попытки (1–1000)', 'Rolls (1–1,000)'], level: ['Уровень зоны', 'Area level'],
    tier: ['Тир карты (0–17)', 'Map tier (0–17)'], character: ['Ур. персонажа', 'Character level'],
    areaQuantity: ['IIQ зоны, %', 'Area IIQ, %'], areaRarity: ['IIR зоны, %', 'Area IIR, %'],
    playerQuantity: ['IIQ игрока, %', 'Player IIQ, %'], playerRarity: ['IIR игрока, %', 'Player IIR, %'],
    affixes: ['Аффиксы редкого', 'Rare affixes'], seed: ['Зерно (seed)', 'Seed'], random: ['Случайное', 'Random'],
    options: ['Зона и опасный мод', 'Area and dangerous mod'],
    areaId: ['ID зоны для кампании, карт гадания и Nightmare', 'Area ID for acts, cards and Nightmare'],
    danger: ['ID или название мода монстра', 'Monster mod ID or name'],
    normalHint: ['Тир 0 без ID зоны или с ID акта включает правила кампании. Уровень персонажа влияет на штраф валюты и карт гадания.', 'Tier 0 uses campaign rules with no area ID or an act area ID. Character level affects currency and divination card penalties.'],
    bossHint: ['Профиль босса сочетается с профилем уникальных монстров. Выбор таблицы добавляет особые награды босса.', 'The boss profile stacks with the unique monster profile. A selected table adds boss-specific rewards.'],
    chestHint: ['На содержимое влияют IIQ и IIR зоны. Бонусы игрока и профили монстров не применяются.', 'Area IIQ and IIR affect contents. Player bonuses and monster profiles do not apply.'],
    empty: ['Здесь появятся результаты серии', 'Your simulation results will appear here'],
    emptyHelp: ['Выберите источник и запустите серию. С тем же зерном можно сравнить два набора весов.', 'Choose a source and run the simulation. Reuse the seed to compare two sets of weights.'],
    model: ['Что учитывает расчёт', 'What the simulation includes'],
    included: ['До выдачи на землю · один игрок в Standard. Учтены игровые таблицы, веса, профили и аффиксы, золото, Awakened, Affliction, Synthesis и обработка Exciting (Well Rolled, спецмоды, имплиситы, усиление и дополнительные расколы).', 'Before ground delivery · solo Standard. Includes game tables, weights, profiles and affixes, gold, Awakened, Affliction, Synthesis and Exciting item effects (Well Rolled, special mods, implicits, Empowered and extra fractures).'],
    outside: ['Без группы, Атласа игрока, первого убийства, квестов и сторонних событий. У ларца 5 базовых ячеек без модов. Для сосуда Ваал показана обычная часть награды без особых фрагментов, камней и смены свойств при осквернении.', 'Excludes party, personal Atlas, first-kill, quest and external event rewards. The general strongbox has 5 base slots and no mods. The Vaal Vessel shows its regular pool without special fragments, gems or corruption rerolls.'],
    draftScope: ['Черновики действуют для Awakened, Affliction, профилей и весов лута, эффектов Exciting. Кампания, Synthesis и Идолы берутся из сохранения. Тир > 0 моделирует карту Атласа, кроме вершинных и убер-боссов. Идолы учитывают уровень зоны и точный ID Nightmare, например MapWorldsSanctuary. Вне карт нужен минимум ниже 68 и снятое ограничение Nightmare.', 'Drafts cover Awakened, Affliction, loot profiles and weights, and Exciting item effects. Campaign, Synthesis and Idols use saved rules. Tier > 0 models an Atlas map except for pinnacle and Uber bosses. Idols check area level and exact Nightmare ID, e.g. MapWorldsSanctuary. Outside maps the minimum must be below 68 with Nightmare restriction off.'],
    stage: ['До выдачи на землю', 'Before ground delivery'],
    omitted: ['Без Affix Tier Window, Perfect Rolls, гнёзд и связей при выпадении, Stacked, Full Stack, подавления, автоопознания, фильтра и подбора. Числа и свойства могут измениться.', 'Excludes Affix Tier Window, Perfect Rolls, drop sockets and links, Stacked, Full Stack, suppression, auto-identify, filters and pickup. Counts and properties may change.'],
    ineligible: ['источник не подходит или отключено', 'source ineligible or disabled'],
    run: ['Запустить серию', 'Run simulation'], running: ['Считаю…', 'Simulating…'],
    active: ['Сохранённые настройки', 'Saved settings'], draft: ['С черновиками', 'With drafts'],
    stale: ['Параметры изменены · повторите серию', 'Settings changed · run again'],
    item: ['Предмет', 'Item'], kind: ['Категория', 'Category'], ilvl: ['Ур.', 'iLvl'], effects: ['Эффекты', 'Effects'],
    stacks: ['Стопки', 'Stacks'], units: ['Кол-во', 'Units'], prev: ['Назад', 'Previous'], next: ['Далее', 'Next'],
    search: ['Поиск предмета или эффекта', 'Search items or effects'], all: ['Все предметы', 'All items'],
    noMatch: ['Нет результатов по этому фильтру', 'No matching drops'], noDrops: ['За серию ничего не выпало', 'No drops in this simulation'],
    hits: ['С добычей', 'With loot'], gold: ['Золото', 'Gold'], currency: ['Валюта', 'Currency'],
    rare: ['Редкие', 'Rares'], unique: ['Уникальные', 'Uniques'], enhanced: ['Улучшено', 'Enhanced'],
    card: ['Карты гадания', 'Divination cards'], map: ['Карты', 'Maps'], scarab: ['Скарабеи', 'Scarabs'],
    charm: ['Чармы', 'Charms'], twwt: ['Самоцвет TWWT', 'TWWT jewel'],
    external: ['afflictionrelics активен, встроенные настройки не применяются', 'afflictionrelics active, built-in settings ignored'],
    idol: ['Идолы', 'Idols'], equipment: ['Снаряжение', 'Equipment'], flask: ['Флаконы', 'Flasks'], gem: ['Гемы', 'Gems'],
    Normal: ['Обычный', 'Normal'], Magic: ['Магический', 'Magic'], Rare: ['Редкий', 'Rare'], Unique: ['Уникальный', 'Unique'],
    corrupted: ['Осквернено', 'Corrupted'], smart: ['Масштаб Exciting', 'Exciting scale'], off: ['выкл.', 'off'],
    reuse: ['Повторить с зерном', 'Reuse seed'], series: ['Серия', 'Series'], drops: ['Добыча', 'Drops'],
    range: ['Строки', 'Rows'], filter: ['Фильтр добычи', 'Loot filter'], penalty: ['Валюта и карты гадания', 'Currency and cards'],
    invalidDraft: ['Проверьте числа в черновиках лута, пробуждённых камней и Affliction.', 'Check the numeric fields in your loot, Awakened and Affliction drafts.'],
    simulation_catalog: ['Сервер не смог загрузить таблицы для черновика. Повторите серию позже.', 'The server could not load the draft drop tables. Try again later.'],
    simulation_limit: ['Слишком большая серия. Уменьшите число попыток или множители добычи.', 'Simulation too large. Reduce the roll count or loot multipliers.'],
    simulation_busy: ['Сервер уже рассчитывает серию. Повторите через несколько секунд.', 'The server is simulating another series. Try again in a few seconds.'],
    simulation_changed: ['Во время расчёта изменился баланс. Запустите серию ещё раз.', 'Balance settings changed during the run. Start a new simulation.'],
    invalid_simulation: ['Некорректные параметры серии.', 'Invalid simulation parameters.']
  };
  const sources = {
    normal: ['Обычный монстр', 'Normal monster'], magic: ['Магический монстр', 'Magic monster'],
    rare: ['Редкий монстр', 'Rare monster'], unique: ['Уникальный монстр', 'Unique monster'],
    map_boss: ['Босс карты', 'Map boss'], pinnacle_boss: ['Вершинный босс', 'Pinnacle boss'], uber_boss: ['Убер-босс', 'Uber boss'],
    rogue_exile: ['Изгнанник-разбойник', 'Rogue exile'], essence: ['Редкий с эссенцией', 'Rare essence monster'],
    tormented: ['Одержимый редкий', 'Possessed rare'], league: ['Редкий монстр лиги', 'Rare league monster'],
    chest: ['Обычный сундук', 'Standard chest'], rich_chest: ['Богатый сундук', 'Rich chest'],
    strongbox: ['Обычный ларец', 'General strongbox'], vaal_vessel: ['Сосуд Ваал · базовый пул', 'Vaal Vessel · regular pool']
  };
  const bosses = {
    '': ['Без особой таблицы', 'No special table'], maven: ['Мейвен', 'The Maven'],
    shaper: ['Создатель', 'The Shaper'], elder: ['Древний', 'The Elder'], sirus: ['Сирус', 'Sirus'],
    exarch: ['Пламенный экзарх', 'The Searing Exarch'], eater: ['Пожиратель миров', 'The Eater of Worlds']
  };
  const tr = a => a[lang === 'ru' ? 0 : 1];
  const t = key => tr(labels[key]);
  const fmt = n => n.toLocaleString(lang === 'ru' ? 'ru-RU' : 'en-US', { maximumFractionDigits: 3 });
  const count = 60;
  const latest = latestRequest();
  let page = 0, pending = false, result, previous = '';

  function choices(el, map, initial) {
    const value = el.options.length ? el.value : initial;
    el.replaceChildren(...Object.entries(map).map(([k, v]) => new Option(tr(v), k)));
    el.value = value;
  }
  function localize() {
    $('panelLootGenerator').querySelectorAll('[data-sim-text]').forEach(el => el.textContent = t(el.dataset.simText));
    choices($('simSource'), sources, 'rare');
    choices($('simBoss'), bosses, 'maven');
    choices($('simFilter'), Object.fromEntries(['all','enhanced','unique','rare','currency','card','scarab','map','gold','gem','idol','charm','twwt','flask','equipment'].map(key => [key, labels[key]])), 'all');
    $('simSeed').placeholder = t('random');
    $('simSearch').placeholder = t('search');
    $('simSearch').setAttribute('aria-label', t('search'));
    $('simFilter').setAttribute('aria-label', t('filter'));
    const example = lang === 'ru' ? 'Например, ' : 'e.g. ';
    $('simAreaId').placeholder = example + 'MapWorldsSanctuary';
    $('simDanger').placeholder = example + 'MonsterEssence';
    update();
    render();
  }
  function context() {
    const source = $('simSource').value;
    return { source, chest: ['chest','rich_chest','strongbox','vaal_vessel'].includes(source),
      affixes: ['rare','essence','tormented','league'].includes(source), boss: ['pinnacle_boss','uber_boss'].includes(source) };
  }
  function drafts() {
    return $('simDraft').checked && (studioNav.dirty('awakened') || studioNav.dirty('affliction') || (lootLoaded && studioNav.dirty('loot')) || (excitingLoaded && studioNav.dirty('exciting')));
  }
  const uniqueFactors = ['globalFactor', 'monsterKillFactor', 'strongboxFactor', 'containerFactor'];
  function uniqueDraft(row) {
    const weights = { monsterRarity: row.monsterRarity || 'any' };
    for (const name of uniqueFactors) weights[name] = row[name] === '' ? null : Number(row[name]);
    return weights;
  }
  function payload() {
    const { source, chest, boss, affixes } = context();
    const number = id => $(id).valueAsNumber;
    const request = { source, rolls: number('simRolls'), areaLevel: number('simLevel'), mapTier: number('simTier'),
      characterLevel: source === 'strongbox' ? 90 : number('simCharacter'), playerQuantity: chest ? 0 : number('simPlayerQ'), playerRarity: chest ? 0 : number('simPlayerR'),
      areaQuantity: number('simAreaQ'), areaRarity: number('simAreaR'), affixes: affixes ? number('simAffixes') : 0,
      boss: boss ? $('simBoss').value : null, areaId: $('simAreaId').value.trim(), dangerMod: chest ? '' : $('simDanger').value.trim(),
      seed: $('simSeed').value ? number('simSeed') : null };
    if ($('simDraft').checked) {
      if (lootLoaded && studioNav.dirty('loot')) {
        request.lootDraft = collectLootConfig();
        if (lootUniqueDrafts.size)
          request.uniqueDrafts = Object.fromEntries([...lootUniqueDrafts].map(([key, row]) => [key, uniqueDraft(row)]));
        if (lootItemDrafts.size) request.itemDrafts = Object.fromEntries([...lootItemDrafts].map(([id, draft]) => [id, Number(draft.value)]));
      }
      if (studioNav.dirty('awakened')) request.awakenedDraft = readAwakened();
      if (studioNav.dirty('affliction')) request.afflictionDraft = readAffliction();
      if (excitingLoaded && studioNav.dirty('exciting')) request.excitingDraft = collectExcitingConfig();
    }
    return request;
  }

  function update() {
    const { source, chest, boss, affixes } = context();
    $('simBossField').classList.toggle('hidden', !boss);
    $('simAffixField').classList.toggle('hidden', !affixes);
    for (const id of ['simPlayerQ','simPlayerR','simDanger']) $(id).disabled = chest;
    $('simCharacter').disabled = source === 'strongbox';
    $('simAffixes').disabled = !affixes;
    $('simHint').textContent = t(chest ? 'chestHint' : boss ? 'bossHint' : 'normalHint');
    const stale = !!result && previous !== JSON.stringify(payload());
    $('simStatus').textContent = t(pending ? 'running' : stale ? 'stale' : drafts() ? 'draft' : 'active');
    $('simStatus').classList.toggle('changed', stale);
    $('simRun').textContent = t(pending ? 'running' : 'run');
    $('simRun').disabled = pending;
  }
  function effectText(row) {
    let value = row.effects;
    if (lang === 'ru') {
      value = value.replaceAll('Well-Rolled', 'Умный ролл').replaceAll('Alva (', 'Альва (')
        .replaceAll('Syndicate (', 'Синдикат (')
        .replaceAll('Extra Fractured Prefix', 'Доп. расколотый префикс').replaceAll('Extra Fractured Suffix', 'Доп. расколотый суффикс')
        .replaceAll('Fractured', 'Раскол').replaceAll('Unique Implicits', 'уникальных собственных свойства')
        .replaceAll('Unique Implicit', 'Уникальное собственное свойство').replaceAll('Empowered', 'Усиление');
    }
    return [value, row.corrupted && t('corrupted')].filter(Boolean).join(' · ');
  }

  function simRowIconHtml(row) {
    const kind = row.kind || 'equipment';
    const rar = row.rarity || 'Normal';
    let art = '';
    if (typeof lootResolveItemArt === 'function') {
      if (kind === 'unique' || rar === 'Unique') art = lootResolveItemArt('unique', row.name, '');
      else if (kind === 'currency' || kind === 'gold' || kind === 'card' || kind === 'scarab') {
        art = lootResolveItemArt(kind, row.name, '');
      }
    }
    if (!art) {
      if (kind === 'gold') art = 'Art/2DItems/Currency/Ruthless/CoinPileTier2';
      else if (kind === 'card') art = 'Art/2DItems/Divination/InventoryIcon';
      else if (kind === 'scarab') art = 'Art/2DItems/Currency/Scarabs/AltLesserScarabMisc';
      else if (kind === 'map') art = 'Art/2DItems/Maps/HarbingerWhite';
      else if (kind === 'flask') art = 'Art/2DItems/Flasks/lifeflask1';
      else if (kind === 'idol') art = 'Art/2DItems/Relics/AtlasRelic1x1';
      else if (kind === 'charm' || kind === 'twwt') art = 'Art/2DItems/Jewels/AfflictionJewel';
    }
    const icoKind = kind === 'card' ? 'cards' : kind === 'gem' ? 'gem' : (kind === 'unique' || rar === 'Unique') ? 'unique' : (kind === 'currency' || kind === 'gold') ? 'currency' : 'item';
    const cls = `sim-ico-frame is-${esc(rar)} is-kind-${esc(kind)}`;
    if (!art) {
      const svg = typeof BS_ICO_SVG !== 'undefined' ? (BS_ICO_SVG[icoKind] || BS_ICO_SVG.item) : '';
      return `<span class="${cls}" aria-hidden="true"><span class="sim-ico-img bs-ico-fallback">${svg}</span></span>`;
    }
    return `<span class="${cls}" aria-hidden="true"><img class="sim-ico-img" width="24" height="24" data-kind="${esc(icoKind)}" decoding="async" alt="" src="/api/portal/icon?art=${encodeURIComponent(art)}&v=3" onerror="bsIconFail(this)"></span>`;
  }

  function simNameTone(row) {
    if (row.rarity === 'Unique' || row.rarity === 'Rare' || row.rarity === 'Magic') return row.rarity;
    if (row.kind === 'currency' || row.kind === 'gold' || row.kind === 'card' || row.kind === 'scarab') return 'Currency';
    if (row.kind === 'gem') return 'Gem';
    return row.rarity || 'Normal';
  }

  function render() {
    $('simEmpty').classList.toggle('hidden', !!result);
    $('simResult').classList.toggle('hidden', !result);
    if (!result) return;
    const { rolls, summary: s, effective: e, seed, draft } = result;
    const metrics = [['hits', fmt(s.hits) + ' / ' + fmt(rolls)], ['stacks', fmt(s.stacks)], ['currency', fmt(s.currency)],
      ['gold', fmt(s.gold)], ['unique', fmt(s.uniques)], ['enhanced', fmt(s.enhanced)]];
    $('simMetrics').innerHTML = metrics.map(([key, value]) =>
      '<div class="sim-metric"><span>' + esc(t(key)) + '</span><strong>' + esc(value) + '</strong></div>').join('');
    $('simUseSeed').textContent = t('reuse') + ' ' + seed;
    $('simSeries').textContent = [
      t('stage'), tr(sources[result.source]), t(draft ? 'draft' : 'active'), 'IIQ ×' + fmt(e.quantity), 'IIR +' + fmt(e.iir) + '% ×' + fmt(e.rarity),
      t('smart') + (e.smartEnabled ? ' ×' + fmt(e.smart) : ' ' + t('off')),
      e.penalty !== 1 && t('penalty') + ' ×' + fmt(e.penalty), t('card') + ' ' + s.cards, t('scarab') + ' ' + s.scarabs, t('map') + ' ' + s.maps, t('gem') + ' ' + s.gems, t('idol') + ' ' + s.idols + (e.idolEligible ? '' : ' (' + t('ineligible') + ')'),
      t('charm') + ' ' + s.charms, t('twwt') + ' ' + s.twwt, result.afflictionExternal && t('external'), t('omitted')
    ].filter(Boolean).join('  ·  ');
    renderRows();
  }

  function renderRows() {
    if (!result) return;
    const filter = $('simFilter').value;
    const q = $('simSearch').value.toLocaleLowerCase().trim();
    const rows = result.items.filter(row => {
      if (filter !== 'all' && filter !== row.kind && filter !== row.rarity.toLowerCase()
          && !(filter === 'enhanced' && row.effects)) return false;
      return !q || [row.name, row.baseName, t(row.kind), t(row.rarity), effectText(row)].join(' ').toLocaleLowerCase().includes(q);
    });
    page = Math.max(0, Math.min(page, Math.ceil(rows.length / count) - 1));
    const start = page * count, end = Math.min(rows.length, start + count);
    $('simRows').innerHTML = rows.slice(start, end).map(row => {
      const base = row.baseName ? '<small>' + esc(row.baseName) + '</small>' : '';
      const detail = ['equipment','flask','map'].includes(row.kind) ? '<small>' + esc(t(row.rarity)) + '</small>' : '';
      const tone = simNameTone(row);
      return `<tr class="sim-row is-${esc(row.rarity)} is-kind-${esc(row.kind)}">
        <td><div class="sim-item-cell">${simRowIconHtml(row)}<div class="sim-item-info"><span class="sim-item-name sim-${esc(tone)}">${esc(row.name)}</span>${base}</div></div></td>
        <td>${esc(t(row.kind))}${detail}</td>
        <td>${row.level || '—'}</td>
        <td class="sim-effects">${esc(effectText(row)) || '—'}</td>
        <td>${fmt(row.count)}</td>
        <td>${fmt(row.units)}</td>
      </tr>`;
    }).join('') || '<tr><td colspan="6" class="sim-none">' + esc(t(result.items.length ? 'noMatch' : 'noDrops')) + '</td></tr>';
    $('simRows').closest('.sim-scroll').scrollTop = 0;
    $('simRange').textContent = t('range') + ' ' + (rows.length ? (start + 1) + '–' + end + ' / ' : '') + rows.length;
    $('simPrev').disabled = !page;
    $('simNext').disabled = end === rows.length;
  }

  function validDrafts() {
    if (!$('simDraft').checked) return true;
    if (studioNav.dirty('awakened') && !validNumbers($('panelAwakened').querySelectorAll('input[type="number"]'), false)) return false;
    if (lootLoaded && studioNav.dirty('loot')) {
      const fields = document.querySelectorAll('#lootSubMonsters input[type="number"]:not(#lDangerMult), #lootSubCategories input[type="number"]');
      if (!validNumbers(fields, false)) return false;
      const validWeight = value => {
        const f = Number(value);
        return !!value?.trim() && Number.isFinite(f) && f >= 0 && f <= 1000000
          && Math.abs(f * 10000 - Math.round(f * 10000)) <= 0.00001;
      };
      for (const { value } of lootItemDrafts.values()) if (!validWeight(value)) return false;
      for (const row of lootUniqueDrafts.values()) {
        if (row.invalid || uniqueFactors.some(name => row[name] !== '' && !validWeight(row[name]))) return false;
      }
    }
    if (studioNav.dirty('affliction') && !validNumbers(document.querySelectorAll('#panelAffliction input[type=number]'), false)) return false;
    return !excitingLoaded || !studioNav.dirty('exciting') || validNumbers(document.querySelectorAll('#panelExciting input[type="number"]'), false);
  }

  async function run(event) {
    event.preventDefault();
    if (pending || !validNumbers($('simForm').querySelectorAll('input[type="number"]:enabled'), true, el => el.id === 'simSeed')) return;
    if (!validDrafts()) { toast(t('invalidDraft')); return; }
    const body = JSON.stringify(payload());
    const current = latest.begin();
    pending = true;
    update();
    try {
      const res = await apiRequest('/api/loot/simulate', {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body
      }, current);
      if (!res.ok || !current()) return;
      if (typeof ensureLootUniqueArtMap === 'function') await ensureLootUniqueArtMap();
      previous = body;
      result = res.data;
      $('simSearch').value = '';
      $('simFilter').value = 'all';
      page = 0;
      render();
    } finally {
      pending = false;
      update();
    }
  }

  function wire() {
    $('simForm').onsubmit = run;
    const changed = () => { latest.cancel(); update(); };
    $('simForm').oninput = changed;
    $('simDraft').onchange = changed;
    $('simSource').onchange = () => {
      const { source } = context();
      if (['pinnacle_boss','uber_boss'].includes(source)) {
        $('simLevel').value = source === 'uber_boss' ? 85 : 84;
        $('simTier').value = 0;
      } else if (source === 'map_boss' && !$('simTier').valueAsNumber) {
        $('simTier').value = 16;
        $('simLevel').value = 83;
      }
      changed();
    };
    $('simPrev').onclick = () => { page--; renderRows(); };
    $('simNext').onclick = () => { page++; renderRows(); };
    $('simSearch').oninput = $('simFilter').onchange = () => { page = 0; renderRows(); };
    $('simUseSeed').onclick = () => {
      if (!result || pending) return;
      $('simSeed').value = result.seed;
      $('simForm').requestSubmit();
    };
  }
  return { wire, localize, update, rerenderRows: renderRows, error: code => Object.hasOwn(labels, code) ? t(code) : null };
})();
