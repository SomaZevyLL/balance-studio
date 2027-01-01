// Shared pure-DOM PoE Loot-Filter Drop Feed renderer for Admin (7075) and Guest Portal (7076).
// Classic script, pure DOM + textContent only, zero raw HTML injection, zero hardcoded hex.
const DF_VIEW_I18N = {
  ru: {
    allCategories: 'Все категории и теги',
    allTiers: 'Любой тир',
    tierJackpot: 'Джекпот / Mirror',
    tierT0: 'Только T0',
    tierT0T1: 'T0–T1',
    tierUber: 'Убер',
    tierBoss: 'Босс',
    allSources: 'Все источники',
    allLeagues: 'Все лиги',
    periodAll: 'За всё время',
    period24h: 'За 24 ч',
    period7d: 'За 7 дн.',
    searchPhAdmin: 'Поиск по предмету, базе, персонажу, аккаунту, зоне...',
    searchPhPortal: 'Предмет, база, персонаж или зона',
    modeCompact: 'Компактный',
    modeDetailed: 'Подробный',
    resetFilters: 'Сбросить фильтры',
    statsTitle: 'Статистика выборки',
    statsShow: 'Показать статистику',
    statsHide: 'Свернуть',
    statMatched: 'По фильтру',
    statJackpots: 'Джекпот / T0',
    statBossUber: 'Босс / Убер',
    statPlayers: 'Игроков',
    rarestTitle: 'Редчайшие находки',
    topPlayersTitle: 'Топ игроков',
    newDropsBanner: n => `Новых находок: ${n} · Показать`,
    areaLvlShort: lvl => `ур. ${lvl}`,
    ilvlShort: lvl => `ilvl ${lvl}`,
    gemStatShort: (lvl, q) => q > 0 ? `ур. ${lvl} / ${q}%` : `ур. ${lvl}`,
    detailSource: 'Источник',
    detailBase: 'База',
    detailIlvl: 'Уровень предмета',
    detailRarity: 'Редкость',
    detailSockets: 'Гнёзда и связи',
    detailGem: 'Камень',
    detailWhere: 'Локация / Лига',
    detailTime: 'Время (UTC)',
    detailStats: 'Свойства предмета',
    unidHiddenNote: 'Неопознан — свойства скрыты',
    noStatsNote: 'Свойства не записаны или отсутствуют для данного типа предмета.',
    shadowBanned: 'Shadow-banned',
    expandAria: 'Показать подробности предмета',
    collapseAria: 'Свернуть подробности предмета',
    sources: {
      uber_boss: 'Убер-босс',
      boss: 'Босс',
      strongbox: 'Ларец',
      league: 'Лига',
      monster: 'Карта / монстр',
      box: 'Коробка',
      unknown: 'Неизвестно',
    },
    mtxTypes: {
      'armour skin': 'Образ брони',
      'body armour skin': 'Образ нагрудника',
      'helmet skin': 'Образ шлема',
      'gloves skin': 'Образ перчаток',
      'boots skin': 'Образ ботинок',
      'weapon skin': 'Образ оружия',
      'shield skin': 'Образ щита',
      'amulet skin': 'Образ амулета',
      'ring skin': 'Образ кольца',
      'armour attachment': 'Украшение спины',
      'helmet attachment': 'Украшение шлема',
      'skill gem effect': 'Эффект камня',
      'aura effect': 'Эффект ауры',
      'weapon effect': 'Эффект оружия',
      'character effect': 'Эффект персонажа',
      'footprints effect': 'Следы',
      'portal effect': 'Эффект портала',
      'flask effect': 'Эффект флакона',
      'hideout item': 'Предмет убежища',
      'hideout decoration': 'Украшение убежища',
      'social frame': 'Рамка профиля',
      'portrait frame': 'Рамка портрета',
      'pet': 'Питомец',
      'mystery box': 'Загадочная коробка',
      'cosmetic': 'Косметика',
    },
    sourceDetails: {
      'from a strongbox': 'из ларца',
      'from strongbox': 'из ларца',
      'from the immortal syndicate': 'Бессмертный Синдикат',
      'from chest': 'из сундука',
      'from boss': 'с босса',
    },
    rarities: {
      Unique: 'Уникальный',
      Rare: 'Редкий',
      Magic: 'Волшебный',
      Normal: 'Обычный',
      Currency: 'Валюта',
      DivinationCard: 'Гадальная карта',
      Gem: 'Камень',
      Cosmetic: 'Косметика',
      MysteryBox: 'Загадочная коробка',
    },
    cats: {
      uber_unique: 'Убер-уник',
      boss_unique: 'Босс-уник',
      unique: 'Уник',
      currency: 'Валюта',
      card: 'Карта',
      scarab: 'Скарабей',
      reliquary_key: 'Ключ / Valdo',
      uber_fragment: 'Убер-фрагмент',
      awakened_foil: 'Awakened / Foil',
      foulborn_vestigial: 'Foulborn / Vestigial',
      idol: 'Идол',
      league_special: 'Лига (Тату/Знамения)',
      six_link: '6-линк',
      fractured: 'Фрактур',
      synthesised: 'Синтез',
      influenced_double_corrupt: '2×Оскв. / Heist',
      rare_jewels_maps: 'T17 / Самоцвет',
      mtx: 'MTX / Косметика',
      mystery_box: 'Коробка MTX',
    },
    tags: {
      jackpot: 'Джекпот',
      mirror: 'Mirror',
      chase_unique: 'Топ-уник',
      uber: 'Убер',
      boss: 'Босс',
      foil: 'Foil',
      awakened: 'Awakened',
      vaal_21: 'Vaal 21',
      high_gem: '21/20+',
      foulborn: 'Foulborn',
      vestigial: 'Vestigial',
      six_link: '6L',
      fractured: 'Фрактур',
      synthesised: 'Синтез',
      double_corrupt: '2×Оскв.',
      experimental: 'Heist / Replica',
      corrupted: 'Оскверн.',
      unidentified: 'Неопозн.',
      t17_map: 'T17',
      rare_jewel: 'Самоцвет',
      pet: 'Питомец',
      hideout: 'Убежище',
    },
  },
  en: {
    allCategories: 'All categories & tags',
    allTiers: 'Any tier',
    tierJackpot: 'Jackpot / Mirror',
    tierT0: 'T0 only',
    tierT0T1: 'T0-T1',
    tierUber: 'Uber',
    tierBoss: 'Boss',
    allSources: 'All sources',
    allLeagues: 'All leagues',
    periodAll: 'All time',
    period24h: 'Last 24h',
    period7d: 'Last 7d',
    searchPhAdmin: 'Search item, base, character, account, area...',
    searchPhPortal: 'Item, base, character or area',
    modeCompact: 'Compact',
    modeDetailed: 'Detailed',
    resetFilters: 'Reset filters',
    statsTitle: 'Drop statistics',
    statsShow: 'Show stats',
    statsHide: 'Hide',
    statMatched: 'Matching',
    statJackpots: 'Jackpot / T0',
    statBossUber: 'Boss / Uber',
    statPlayers: 'Players',
    rarestTitle: 'Rarest finds',
    topPlayersTitle: 'Top players',
    newDropsBanner: n => `New drops: ${n} · Show`,
    areaLvlShort: lvl => `lvl ${lvl}`,
    ilvlShort: lvl => `ilvl ${lvl}`,
    gemStatShort: (lvl, q) => q > 0 ? `lvl ${lvl} / ${q}%` : `lvl ${lvl}`,
    detailSource: 'Source',
    detailBase: 'Base type',
    detailIlvl: 'Item level',
    detailRarity: 'Rarity',
    detailSockets: 'Sockets & links',
    detailGem: 'Gem',
    detailWhere: 'Area / League',
    detailTime: 'Time (UTC)',
    detailStats: 'Item modifiers',
    unidHiddenNote: 'Unidentified — properties hidden',
    noStatsNote: 'No modifier snapshot recorded for this item type.',
    shadowBanned: 'Shadow-banned',
    expandAria: 'Expand item details',
    collapseAria: 'Collapse item details',
    sources: {
      uber_boss: 'Uber Boss',
      boss: 'Boss',
      strongbox: 'Strongbox',
      league: 'League',
      monster: 'Map / Monster',
      box: 'Mystery Box',
      unknown: 'Unknown',
    },
    mtxTypes: {
      'armour skin': 'Armour Skin',
      'body armour skin': 'Body Armour Skin',
      'helmet skin': 'Helmet Skin',
      'gloves skin': 'Gloves Skin',
      'boots skin': 'Boots Skin',
      'weapon skin': 'Weapon Skin',
      'shield skin': 'Shield Skin',
      'amulet skin': 'Amulet Skin',
      'ring skin': 'Ring Skin',
      'armour attachment': 'Armour Attachment',
      'helmet attachment': 'Helmet Attachment',
      'skill gem effect': 'Skill Gem Effect',
      'aura effect': 'Aura Effect',
      'weapon effect': 'Weapon Effect',
      'character effect': 'Character Effect',
      'footprints effect': 'Footprints Effect',
      'portal effect': 'Portal Effect',
      'flask effect': 'Flask Effect',
      'hideout item': 'Hideout Item',
      'hideout decoration': 'Hideout Decoration',
      'social frame': 'Social Frame',
      'portrait frame': 'Portrait Frame',
      'pet': 'Pet',
      'mystery box': 'Mystery Box',
      'cosmetic': 'Cosmetic',
    },
    sourceDetails: {
      'from a strongbox': 'from a strongbox',
      'from strongbox': 'from a strongbox',
      'from the immortal syndicate': 'from The Immortal Syndicate',
      'from chest': 'from chest',
      'from boss': 'from boss',
    },
    rarities: {
      Unique: 'Unique',
      Rare: 'Rare',
      Magic: 'Magic',
      Normal: 'Normal',
      Currency: 'Currency',
      DivinationCard: 'Divination Card',
      Gem: 'Gem',
      Cosmetic: 'Cosmetic',
      MysteryBox: 'Mystery Box',
    },
    cats: {
      uber_unique: 'Uber Unique',
      boss_unique: 'Boss Unique',
      unique: 'Unique',
      currency: 'Currency',
      card: 'Div. Card',
      scarab: 'Scarab',
      reliquary_key: 'Key / Valdo',
      uber_fragment: 'Uber Fragment',
      awakened_foil: 'Awakened / Foil',
      foulborn_vestigial: 'Foulborn / Vestigial',
      idol: 'Idol',
      league_special: 'League Special',
      six_link: '6-Link',
      fractured: 'Fractured',
      synthesised: 'Synthesised',
      influenced_double_corrupt: '2xCorrupt / Heist',
      rare_jewels_maps: 'T17 / Jewel',
      mtx: 'MTX / Cosmetic',
      mystery_box: 'Mystery Box',
    },
    tags: {
      jackpot: 'Jackpot',
      mirror: 'Mirror',
      chase_unique: 'Chase',
      uber: 'Uber',
      boss: 'Boss',
      foil: 'Foil',
      awakened: 'Awakened',
      vaal_21: 'Vaal 21',
      high_gem: '21/20+',
      foulborn: 'Foulborn',
      vestigial: 'Vestigial',
      six_link: '6L',
      fractured: 'Fractured',
      synthesised: 'Synthesised',
      double_corrupt: '2xCorrupt',
      experimental: 'Heist / Replica',
      corrupted: 'Corrupted',
      unidentified: 'Unid',
      t17_map: 'T17',
      rare_jewel: 'Jewel',
      pet: 'Pet',
      hideout: 'Hideout',
    },
  },
};

const dropFeedView = (() => {
  const MIRROR_JACKPOT_NAMES = new Set([
    'mirror of kalandra',
    "hinekora's lock",
    'mirror shard',
    'house of mirrors',
    'the apothecary',
  ]);
  const T0_JACKPOT_NAMES = new Set([
    'mageblood',
    'headhunter',
    'original sin',
    "kalandra's touch",
  ]);
  const PRIMARY_CAT_ORDER = [
    'uber_unique', 'boss_unique', 'unique', 'currency', 'card', 'scarab',
    'reliquary_key', 'uber_fragment', 'awakened_foil', 'foulborn_vestigial',
    'idol', 'league_special', 'six_link', 'fractured', 'synthesised',
    'influenced_double_corrupt', 'rare_jewels_maps', 'mtx', 'mystery_box',
  ];
  const SOCKET_MAP = { R: 'red', G: 'green', B: 'blue', W: 'white', A: 'abyss', D: 'delve' };
  const SVG_NS = 'http://www.w3.org/2000/svg';

  function el(tag, cls, text, props) {
    const node = document.createElement(tag);
    if (cls) node.className = cls;
    if (text != null) node.textContent = String(text);
    if (props) Object.assign(node, props);
    return node;
  }

  function dict(lang) {
    return DF_VIEW_I18N[lang === 'en' ? 'en' : 'ru'];
  }

  function readPref(key, fallback) {
    try {
      if (typeof bsStorage !== 'undefined' && typeof bsStorage.get === 'function') {
        const v = bsStorage.get(key);
        return v == null || v === '' ? fallback : v;
      }
    } catch { }
    return fallback;
  }

  function writePref(key, val) {
    try {
      if (typeof bsStorage !== 'undefined' && typeof bsStorage.set === 'function') {
        bsStorage.set(key, String(val));
      }
    } catch { }
  }

  function entryTags(e) {
    if (Array.isArray(e?.tags) && e.tags.length > 0) return e.tags;
    const out = [];
    if (e?.category) out.push(e.category);
    if (e?.tier) out.push(String(e.tier).toLowerCase());
    if (e?.foil) out.push('foil');
    if (e?.links >= 6) out.push('six_link');
    if (e?.corrupted) out.push('corrupted');
    if (e?.foulborn) out.push('foulborn');
    if (e?.vestigial) out.push('vestigial');
    if (e?.fractured) out.push('fractured');
    if (e?.synthesised) out.push('synthesised');
    return out;
  }

  function hasTag(e, tag) {
    const want = String(tag).toLowerCase();
    return entryTags(e).some(t => String(t).toLowerCase() === want);
  }

  function isUnidMasked(e) {
    return e?.identified === false
      && (!e.tier || e.tier === '')
      && e.itemName === e.baseType;
  }

  function isMirrorJackpot(e) {
    if (!e || e.rarity === 'Rare' || isUnidMasked(e)) return false;
    const nm = String(e.itemName || '').toLowerCase();
    return MIRROR_JACKPOT_NAMES.has(nm) || hasTag(e, 'mirror');
  }

  function isTopJackpot(e) {
    if (!e || e.rarity === 'Rare' || isUnidMasked(e)) return false;
    if (isMirrorJackpot(e)) return true;
    const nm = String(e.itemName || '').toLowerCase();
    return T0_JACKPOT_NAMES.has(nm)
      || String(e.tier || '').toUpperCase() === 'T0'
      || hasTag(e, 't0')
      || hasTag(e, 'jackpot');
  }

  function resolveVisualTone(e) {
    if (!e) return 'currency';
    if (isMirrorJackpot(e)) return 'mirror';
    const cat = String(e.category || '');
    if (cat === 'mtx' || cat === 'mystery_box') return 'mtx';
    if (e.foil || hasTag(e, 'foil')) return 'foil';
    if (cat === 'uber_unique' || cat === 'uber_fragment' || hasTag(e, 'uber')) return 'uber';
    if (cat === 'boss_unique' || hasTag(e, 'boss')) return 'boss';
    if (cat === 'idol') return 'idol';
    if (cat === 'unique') {
      const tr = String(e.tier || '').toUpperCase();
      if (tr === 'T0' || hasTag(e, 't0')) return 't0';
      if (tr === 'T1' || hasTag(e, 't1')) return 't1';
      return 'unique';
    }
    if (cat === 'card') return 'card';
    if (cat === 'awakened_foil') return 'gem';
    if (cat === 'six_link') return 'sixlink';
    if (cat === 'reliquary_key') return 'reliquary';
    if (cat === 'foulborn_vestigial') return 'foulborn';
    if (cat === 'fractured') return 'fractured';
    if (cat === 'synthesised') return 'synth';
    if (cat === 'influenced_double_corrupt') return 'corrupt';
    if (cat === 'league_special') return 'league';
    if (cat === 'scarab') return 'scarab';
    if (cat === 'rare_jewels_maps') return 'rare';
    return 'currency';
  }

  function rarityRank(e) {
    if (!e) return 0;
    if (isMirrorJackpot(e)) return 100;
    const cat = String(e.category || '');
    const tr = String(e.tier || '').toUpperCase();
    if (cat === 'uber_unique' && e.foil) return 96;
    if (tr === 'T0' || hasTag(e, 't0')) return e.foil ? 95 : 92;
    if (cat === 'uber_unique') return 88;
    if (cat === 'mystery_box') return 84;
    if (e.foil) return 80;
    if (cat === 'boss_unique') return 76;
    if (hasTag(e, 'chase_unique')) return 75;
    if (cat === 'reliquary_key') return 72;
    if (cat === 'uber_fragment') return 70;
    if (tr === 'T1' || hasTag(e, 't1')) return 68;
    if (cat === 'card') return 64;
    if (cat === 'awakened_foil') return 62;
    if (cat === 'mtx') return 60;
    if (cat === 'idol') return 56;
    if (cat === 'foulborn_vestigial') return 54;
    if (cat === 'currency') return 50;
    if (cat === 'scarab') return 46;
    if (cat === 'six_link') return 40;
    return 30;
  }

  function formatRelativeTime(iso, lang) {
    if (!iso) return '—';
    const ts = Date.parse(iso);
    if (!Number.isFinite(ts)) return String(iso);
    const diffSec = Math.max(0, Math.floor((Date.now() - ts) / 1000));
    if (diffSec < 60) return lang === 'en' ? `${diffSec}s ago` : `${diffSec} с назад`;
    const diffMin = Math.floor(diffSec / 60);
    if (diffMin < 60) return lang === 'en' ? `${diffMin}m ago` : `${diffMin} мин назад`;
    const diffHr = Math.floor(diffMin / 60);
    if (diffHr < 24) return lang === 'en' ? `${diffHr}h ago` : `${diffHr} ч назад`;
    const diffDays = Math.floor(diffHr / 24);
    if (diffDays < 7) return lang === 'en' ? `${diffDays}d ago` : `${diffDays} д назад`;
    return new Date(ts).toISOString().slice(0, 16).replace('T', ' ') + ' UTC';
  }

  function formatUtcTime(iso) {
    if (!iso) return '—';
    const ts = Date.parse(iso);
    if (!Number.isFinite(ts)) return String(iso);
    return new Date(ts).toISOString().slice(0, 19).replace('T', ' ') + ' UTC';
  }

  function localizeMtxBaseType(baseType, lang) {
    if (!baseType || lang === 'en') return baseType || '';
    const d = dict(lang);
    const key = String(baseType).trim().toLowerCase();
    return (d.mtxTypes && d.mtxTypes[key]) || baseType;
  }

  function localizeSourceDetail(detail, lang) {
    if (!detail) return '';
    const raw = String(detail).trim();
    if (lang === 'en') return raw;
    const d = dict(lang);
    const low = raw.toLowerCase();
    if (d.sourceDetails && d.sourceDetails[low]) return d.sourceDetails[low];
    if (low.startsWith('from ')) return raw.slice(5).trim();
    return raw;
  }

  function resolveMtxSvgKey(e) {
    if (!e) return 'mtx';
    if (e.category === 'mystery_box') return 'mystery_box';
    const b = String(e.baseType || '').toLowerCase();
    if (b.includes('pet')) return 'mtx_pet';
    if (b.includes('hideout')) return 'mtx_hideout';
    if (b.includes('frame')) return 'mtx_frame';
    if (b.includes('gem') || b.includes('aura') || b.includes('effect') || b.includes('portal')) return 'mtx_effect';
    if (b.includes('armour') || b.includes('helmet') || b.includes('glove') || b.includes('boot') || b.includes('skin') || b.includes('attachment')) return 'mtx_armour';
    return 'mtx';
  }

  function buildSvgFallback(tone, iconKey) {
    const svg = document.createElementNS(SVG_NS, 'svg');
    svg.setAttribute('viewBox', '0 0 24 24');
    svg.setAttribute('fill', 'none');
    svg.setAttribute('stroke', 'currentColor');
    svg.setAttribute('stroke-width', '1.7');
    svg.setAttribute('stroke-linecap', 'round');
    svg.setAttribute('stroke-linejoin', 'round');
    svg.setAttribute('aria-hidden', 'true');
    svg.classList.add('df-ico-svg');

    const paths = {
      mirror: ['M12 2l3 7 7 3-7 3-3 7-3-7-7-3 7-3z'],
      mtx: ['M12 3l6 4v5c0 4-2.5 7-6 9-3.5-2-6-5-6-9V7l6-4z', 'M12 8v5', 'M9.5 10.5h5'],
      mystery_box: ['M3 8h18v12H3z', 'M2 5h20v3H2z', 'M12 5v15', 'M12 5c-1.5-2-4-2-4 0h8c0-2-2.5-2-4 0z'],
      mtx_armour: ['M7 4l5 2 5-2 3 4-3 2v10H7V10L4 8l3-4z'],
      mtx_effect: ['M12 2l2.2 5.8L20 10l-5.8 2.2L12 18l-2.2-5.8L4 10l5.8-2.2z', 'M18 16l1 2.5L21.5 19.5 19 20.5 18 23l-1-2.5-2.5-1 2.5-1z'],
      mtx_pet: ['M6 15c0-3 2.5-5 6-5s6 2 6 5-2 5-6 5-6-2-6-5z', 'M7 8.5a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3z', 'M12 7a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3z', 'M17 8.5a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3z'],
      mtx_hideout: ['M3 11l9-7 9 7', 'M6 10v10h12V10', 'M10 20v-5h4v5'],
      mtx_frame: ['M4 4h16v16H4z', 'M7 7h10v10H7z'],
      card: ['M6 3h12v18H6z', 'M9 8h6', 'M9 12h6', 'M9 16h4'],
      gem: ['M12 2l7 6-7 14-7-14z', 'M5 8h14'],
      idol: ['M8 4h8l2 5-6 11-6-11z', 'M10 9h4'],
      sixlink: ['M7 6a2 2 0 1 0 0 4 2 2 0 0 0 0-4z', 'M17 6a2 2 0 1 0 0 4 2 2 0 0 0 0-4z', 'M7 14a2 2 0 1 0 0 4 2 2 0 0 0 0-4z', 'M17 14a2 2 0 1 0 0 4 2 2 0 0 0 0-4z', 'M9 8h6', 'M9 16h6', 'M17 10v4'],
      uber: ['M4 17l2-9 6 4 6-4 2 9z', 'M4 17h16'],
      boss: ['M12 3a7 7 0 0 0-7 7c0 2.7 1.5 5 3.5 6.2V19h7v-2.8C17.5 15 19 12.7 19 10a7 7 0 0 0-7-7z', 'M9.5 10.5h.01', 'M14.5 10.5h.01'],
      currency: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z', 'M12 7v10', 'M9 10h6'],
    };
    const list = paths[iconKey || tone] || paths[tone] || ['M12 3l8 4.5v9L12 21l-8-4.5v-9z', 'M12 12l8-4.5', 'M12 12v9', 'M12 12L4 7.5'];
    for (const d of list) {
      const p = document.createElementNS(SVG_NS, 'path');
      p.setAttribute('d', d);
      svg.append(p);
    }
    return svg;
  }

  function buildIconNode(art, tone, size, entry) {
    const wrap = el('div', 'df-row-ico df-ico-tone-' + tone);
    const iconKey = tone === 'mtx' ? resolveMtxSvgKey(entry) : tone;
    wrap.append(window.bsSprites.image(art, {
      kind: tone, size, cls: 'df-ico-img', fallback: () => buildSvgFallback(tone, iconKey)
    }));
    return wrap;
  }

  function buildSocketsNode(socketsStr, compact) {
    if (!socketsStr) return null;
    const groups = String(socketsStr).trim().split(/\s+/).filter(Boolean);
    if (groups.length === 0) return null;
    const wrap = el('span', 'df-sockets' + (compact ? ' is-compact' : ''));
    wrap.title = socketsStr;
    groups.forEach((grp, gIdx) => {
      if (gIdx > 0) wrap.append(el('span', 'df-sock-gap'));
      const gWrap = el('span', 'df-sock-group');
      const cols = grp.split('-').filter(Boolean);
      cols.forEach((ch, cIdx) => {
        if (cIdx > 0) gWrap.append(el('span', 'df-sock-link'));
        const cls = SOCKET_MAP[ch.toUpperCase()] || 'white';
        gWrap.append(el('span', 'df-sock df-sock-' + cls));
      });
      wrap.append(gWrap);
    });
    return wrap;
  }

  function filterEntries(entries, f, isAdmin) {
    if (!Array.isArray(entries) || entries.length === 0) return [];
    const cat = String(f.category || '').trim().toLowerCase();
    const tier = String(f.tier || '').trim().toLowerCase();
    const source = String(f.source || '').trim().toLowerCase();
    const league = String(f.league || '').trim().toLowerCase();
    const period = String(f.period || '').trim().toLowerCase();
    const q = String(f.query || '').trim().toLowerCase();

    let cutoffMs = 0;
    if (period === '24h') cutoffMs = Date.now() - 24 * 3600 * 1000;
    else if (period === '7d') cutoffMs = Date.now() - 7 * 24 * 3600 * 1000;

    return entries.filter(e => {
      if (!e) return false;
      if (cat && cat !== 'all') {
        const eCat = String(e.category || '').toLowerCase();
        if (eCat !== cat && !hasTag(e, cat)) return false;
      }
      if (tier && tier !== 'all') {
        const tr = String(e.tier || '').toLowerCase();
        if (tier === 'jackpot') {
          if (!isTopJackpot(e)) return false;
        } else if (tier === 't0') {
          if (tr !== 't0' && !hasTag(e, 't0') && !isMirrorJackpot(e)) return false;
        } else if (tier === 't0t1') {
          if (tr !== 't0' && tr !== 't1' && !hasTag(e, 't0') && !hasTag(e, 't1') && !isMirrorJackpot(e)) return false;
        } else if (tier === 'uber') {
          if (e.category !== 'uber_unique' && e.category !== 'uber_fragment' && !hasTag(e, 'uber')) return false;
        } else if (tier === 'boss') {
          if (e.category !== 'boss_unique' && e.category !== 'uber_unique' && !hasTag(e, 'boss') && !hasTag(e, 'uber')) return false;
        } else if (tr !== tier && !hasTag(e, tier)) {
          return false;
        }
      }
      if (source && source !== 'all') {
        if (String(e.source || 'unknown').toLowerCase() !== source) return false;
      }
      if (league && league !== 'all') {
        if (String(e.league || '').toLowerCase() !== league) return false;
      }
      if (cutoffMs > 0) {
        const ts = Date.parse(e.timestampUtc || '');
        if (Number.isFinite(ts) && ts < cutoffMs) return false;
      }
      if (q) {
        const hay = [
          e.itemName, e.baseType, e.character, e.areaName, e.league, e.sourceDetail,
          isAdmin ? e.account : '',
          ...entryTags(e),
        ].join(' ').toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });
  }

  function computeStats(entries) {
    const byCat = new Map();
    const byPlayer = new Map();
    let jackpots = 0;
    let bossUber = 0;

    for (const e of entries) {
      const cat = e.category || 'unique';
      byCat.set(cat, (byCat.get(cat) || 0) + 1);
      const ch = e.character || 'Exile';
      byPlayer.set(ch, (byPlayer.get(ch) || 0) + 1);
      if (isTopJackpot(e)) jackpots++;
      if (cat === 'boss_unique' || cat === 'uber_unique' || e.source === 'boss' || e.source === 'uber_boss') bossUber++;
    }

    // Deduplicate rarest finds by itemName while preserving count (e.g. Hinekora's Lock ×3).
    const rarestSorted = [...entries]
      .sort((a, b) => rarityRank(b) - rarityRank(a) || Date.parse(b.timestampUtc || 0) - Date.parse(a.timestampUtc || 0));
    const rarestByName = new Map();
    for (const item of rarestSorted) {
      const name = String(item.itemName || item.baseType || item.id).toLowerCase();
      const key = item.rarity === 'Rare' ? 'rare\0' + item.baseType + '\0' + name : name;
      if (!rarestByName.has(key)) {
        rarestByName.set(key, { item, count: 1 });
      } else {
        rarestByName.get(key).count++;
      }
    }
    const rarest = [...rarestByName.values()].slice(0, 4);

    const topPlayers = [...byPlayer.entries()]
      .sort((a, b) => b[1] - a[1] || a[0].localeCompare(b[0]))
      .slice(0, 4);

    return {
      total: entries.length,
      jackpots,
      bossUber,
      uniquePlayers: byPlayer.size,
      byCat,
      rarest,
      topPlayers,
    };
  }

  function buildTagPills(e, d, isAdmin) {
    const wrap = el('span', 'df-tags');
    const seen = new Set();
    const push = (cls, text) => {
      const key = text.toLowerCase();
      if (!text || seen.has(key)) return;
      seen.add(key);
      wrap.append(el('span', 'df-tag ' + cls, text));
    };

    if (isMirrorJackpot(e)) push('df-tag-mirror', '★ ' + d.tags.jackpot);
    if (e.tier && !isUnidMasked(e)) {
      const tr = String(e.tier);
      const trLow = tr.toLowerCase();
      const cls = trLow === 't0' || trLow === 'mirror' ? 'df-tag-t0'
        : trLow === 't1' ? 'df-tag-t1'
        : trLow === 'uber' ? 'df-tag-uber'
        : trLow === 'boss' ? 'df-tag-boss'
        : 'df-tag-tier';
      push(cls, tr);
    }
    if (e.stackSize > 1) push('df-tag-stack', '×' + Number(e.stackSize));

    const tags = entryTags(e);
    for (const rawTag of tags) {
      const k = String(rawTag).toLowerCase();
      if (k === String(e.category || '').toLowerCase()) continue;
      if (k === 'unique' || k === 'currency' || k === 'card' || k === 'scarab') continue;
      if (/^t[0-6]$/.test(k) && e.tier && String(e.tier).toLowerCase() === k) continue;
      if (k === 'mirror' || k === 'jackpot') continue;
      if (k === 'foil') push('df-tag-foil', d.tags.foil);
      else if (k === 'uber') push('df-tag-uber', d.tags.uber);
      else if (k === 'boss') push('df-tag-boss', d.tags.boss);
      else if (k === 'chase_unique') push('df-tag-chase', '★ ' + d.tags.chase_unique);
      else if (k === 'six_link') push('df-tag-link', d.tags.six_link);
      else if (k === 'awakened') push('df-tag-gem', d.tags.awakened);
      else if (k === 'vaal_21') push('df-tag-gem', d.tags.vaal_21);
      else if (k === 'high_gem') push('df-tag-gem', e.gemLevel > 0 ? `${e.gemLevel}/${e.gemQuality || 0}` : d.tags.high_gem);
      else if (k === 'foulborn') push('df-tag-foulborn', d.tags.foulborn);
      else if (k === 'vestigial') push('df-tag-foulborn', d.tags.vestigial);
      else if (k === 'fractured') push('df-tag-fractured', d.tags.fractured);
      else if (k === 'synthesised') push('df-tag-synth', d.tags.synthesised);
      else if (k === 'double_corrupt') push('df-tag-corrupt', d.tags.double_corrupt);
      else if (k === 'experimental') push('df-tag-league', d.tags.experimental);
      else if (k === 't17_map') push('df-tag-uber', d.tags.t17_map);
      else if (k === 'pet') push('df-tag-mtx', d.tags.pet);
      else if (k === 'hideout') push('df-tag-mtx', d.tags.hideout);
    }

    if (e.links >= 6) push('df-tag-link', Number(e.links) + 'L');
    if (e.foil) push('df-tag-foil', d.tags.foil);
    if (e.corrupted) push('df-tag-corrupt', d.tags.corrupted);
    if (e.identified === false) push('df-tag-unid', d.tags.unidentified);
    if (isAdmin && e.shadowBanned) push('df-tag-shadow', d.shadowBanned);

    return wrap;
  }

  function buildDetailCard(e, d, lang) {
    const box = el('div', 'df-detail');
    const grid = el('div', 'df-detail-grid');

    const addCell = (label, value, nodeVal) => {
      const cell = el('div', 'df-detail-cell');
      cell.append(el('span', 'df-detail-lbl', label));
      if (nodeVal) cell.append(nodeVal);
      else cell.append(el('strong', 'df-detail-val', value || '—'));
      grid.append(cell);
    };

    const srcKey = e.source || 'unknown';
    const cleanDetail = localizeSourceDetail(e.sourceDetail, lang);
    const srcTxt = (d.sources[srcKey] || srcKey) + (cleanDetail ? ' · ' + cleanDetail : '');
    addCell(d.detailSource, srcTxt);
    const baseTxt = (e.category === 'mtx' || e.category === 'mystery_box')
      ? localizeMtxBaseType(e.baseType || e.itemName, lang)
      : (e.baseType || e.itemName);
    addCell(d.detailBase, baseTxt);
    if (e.itemLevel > 0) addCell(d.detailIlvl, String(e.itemLevel));
    if (e.rarity) addCell(d.detailRarity, d.rarities[e.rarity] || e.rarity);
    if (e.gemLevel > 0) addCell(d.detailGem, d.gemStatShort(e.gemLevel, e.gemQuality || 0));
    if (e.sockets) {
      const sockWrap = el('div', 'df-detail-sock-wrap');
      const sNode = buildSocketsNode(e.sockets, false);
      if (sNode) sockWrap.append(sNode);
      if (e.links >= 2) sockWrap.append(el('span', 'df-tag df-tag-link', e.links + 'L'));
      addCell(d.detailSockets, null, sockWrap);
    }
    const whereTxt = (e.areaName || 'Wraeclast') + (e.areaLevel > 0 ? ' (' + d.areaLvlShort(e.areaLevel) + ')' : '') + ' · ' + (e.league || 'Standard');
    addCell(d.detailWhere, whereTxt);
    addCell(d.detailTime, formatUtcTime(e.timestampUtc));

    box.append(grid);

    if (e.identified === false) {
      box.append(el('div', 'df-detail-unid-note', d.unidHiddenNote));
    } else if (Array.isArray(e.stats) && e.stats.length > 0) {
      const statsBlock = el('div', 'df-detail-stats');
      statsBlock.append(el('div', 'df-detail-stats-title', d.detailStats));
      const ul = el('ul', 'df-detail-stats-list');
      for (const line of e.stats) {
        const isImp = String(line).startsWith('[Implicit]') || String(line).startsWith('[Enchant]');
        ul.append(el('li', isImp ? 'is-imp' : '', line));
      }
      statsBlock.append(ul);
      box.append(statsBlock);
    }

    return box;
  }

  /**
   * Mounts a complete interactive Drop Feed viewer (filters + stats + live new-drops banner + list)
   * into `host`. Shared identically by Admin (:7075) and Guest Portal (:7076).
   */
  function createFeedController(opts) {
    const isAdmin = !!opts.isAdmin;
    const prefPrefix = isAdmin ? 'bs_df_admin_' : 'bs_df_portal_';

    let lang = opts.lang === 'en' ? 'en' : 'ru';
    let allEntries = [];
    let allLeagues = [];
    let totalCount = 0;
    let knownIds = new Set();
    let freshIds = new Set();
    let expandedIds = new Set();
    let pendingPayload = null;
    let statsOpen = readPref(prefPrefix + 'stats', '0') !== '0';
    let mode = readPref(prefPrefix + 'mode', 'compact') === 'detailed' ? 'detailed' : 'compact';

    const filters = {
      category: '',
      tier: '',
      source: '',
      league: readPref(prefPrefix + 'league', ''),
      period: '',
      query: '',
    };

    const root = el('div', 'df-view');

    // Filter toolbar
    const toolbar = el('div', 'df-toolbar');
    const catSel = el('select', 'input-sm df-flt-cat');
    const tierSel = el('select', 'input-sm df-flt-tier');
    const srcSel = el('select', 'input-sm df-flt-src');
    const lgSel = el('select', 'input-sm df-flt-league');
    const periodSel = el('select', 'input-sm df-flt-period');
    const searchInp = el('input', 'input-sm df-search', null, { type: 'search' });
    const modeWrap = el('div', 'df-mode-seg');
    const btnCompact = el('button', 'df-mode-btn', null, { type: 'button' });
    const btnDetailed = el('button', 'df-mode-btn', null, { type: 'button' });
    modeWrap.append(btnCompact, btnDetailed);
    const btnResetFlt = el('button', 'btn sm ghost df-reset-flt', null, { type: 'button' });
    btnResetFlt.hidden = true;

    toolbar.append(catSel, tierSel, srcSel, lgSel, periodSel, searchInp, modeWrap, btnResetFlt);

    // Stats strip
    const statsBox = el('div', 'df-stats-card');
    const statsHead = el('div', 'df-stats-head');
    const statsTitleEl = el('strong', 'df-stats-title');
    const statsToggleBtn = el('button', 'btn sm ghost df-stats-toggle', null, { type: 'button' });
    statsHead.append(statsTitleEl, statsToggleBtn);
    const statsBody = el('div', 'df-stats-body');
    statsBox.append(statsHead, statsBody);

    // New drops banner (when user scrolled down)
    const newBanner = el('button', 'df-new-banner', null, { type: 'button' });
    newBanner.hidden = true;

    // List host
    const listWrap = el('div', 'df-list-host');

    root.append(toolbar, statsBox, newBanner, listWrap);

    function syncSelectOptions() {
      const d = dict(lang);

      // Category select
      catSel.setAttribute('aria-label', d.allCategories);
      catSel.replaceChildren(el('option', '', d.allCategories, { value: '' }));
      for (const k of PRIMARY_CAT_ORDER) {
        catSel.append(el('option', '', d.cats[k] || k, { value: k }));
      }
      catSel.append(el('option', '', '★ ' + d.tags.jackpot, { value: 'jackpot' }));
      catSel.append(el('option', '', '✦ ' + d.tags.foil, { value: 'foil' }));
      catSel.value = filters.category;

      // Tier select
      tierSel.setAttribute('aria-label', d.allTiers);
      tierSel.replaceChildren(
        el('option', '', d.allTiers, { value: '' }),
        el('option', '', d.tierJackpot, { value: 'jackpot' }),
        el('option', '', d.tierT0, { value: 't0' }),
        el('option', '', d.tierT0T1, { value: 't0t1' }),
        el('option', '', d.tierUber, { value: 'uber' }),
        el('option', '', d.tierBoss, { value: 'boss' })
      );
      tierSel.value = filters.tier;

      // Source select
      srcSel.setAttribute('aria-label', d.allSources);
      srcSel.replaceChildren(el('option', '', d.allSources, { value: '' }));
      for (const sk of ['uber_boss', 'boss', 'strongbox', 'league', 'monster', 'box', 'unknown']) {
        srcSel.append(el('option', '', d.sources[sk] || sk, { value: sk }));
      }
      srcSel.value = filters.source;

      // League select
      lgSel.setAttribute('aria-label', d.allLeagues);
      lgSel.replaceChildren(el('option', '', d.allLeagues, { value: '' }));
      for (const lg of allLeagues) {
        lgSel.append(el('option', '', lg, { value: lg }));
      }
      if (filters.league && !allLeagues.includes(filters.league)) {
        if (allLeagues.length > 0) {
          filters.league = '';
          writePref(prefPrefix + 'league', '');
        }
      }
      lgSel.value = filters.league;

      // Period select
      periodSel.setAttribute('aria-label', d.periodAll);
      periodSel.replaceChildren(
        el('option', '', d.periodAll, { value: '' }),
        el('option', '', d.period24h, { value: '24h' }),
        el('option', '', d.period7d, { value: '7d' })
      );
      periodSel.value = filters.period;

      searchInp.placeholder = isAdmin ? d.searchPhAdmin : d.searchPhPortal;
      searchInp.setAttribute('aria-label', searchInp.placeholder);
      searchInp.value = filters.query;
      btnCompact.textContent = d.modeCompact;
      btnDetailed.textContent = d.modeDetailed;
      btnCompact.classList.toggle('is-active', mode === 'compact');
      btnDetailed.classList.toggle('is-active', mode === 'detailed');
      btnResetFlt.textContent = d.resetFilters;
      statsTitleEl.textContent = d.statsTitle;
      statsToggleBtn.textContent = statsOpen ? d.statsHide : d.statsShow;
      statsBody.hidden = !statsOpen;
      statsToggleBtn.setAttribute('aria-expanded', String(statsOpen));
    }

    function hasActiveFilters() {
      return !!(filters.category || filters.tier || filters.source || filters.league || filters.period || filters.query.trim());
    }

    function renderStats(filtered) {
      const d = dict(lang);
      statsBody.replaceChildren();
      statsBox.hidden = !filtered.length;
      if (!statsOpen || !filtered.length) return;

      const st = computeStats(filtered);
      const allSt = computeStats(allEntries);

      // Row 1: KPI summary counters
      const metrics = el('div', 'df-stats-metrics');
      const addMetric = (lbl, val, toneCls) => {
        const tile = el('div', 'df-stat-pill' + (toneCls ? ' ' + toneCls : ''));
        tile.append(el('span', 'df-stat-lbl', lbl), el('strong', 'df-stat-val', val));
        metrics.append(tile);
      };
      addMetric(d.statMatched, `${st.total}${totalCount > st.total ? ' / ' + totalCount : ''}`, '');
      addMetric(d.statJackpots, String(st.jackpots), st.jackpots > 0 ? 'is-gold' : '');
      addMetric(d.statBossUber, String(st.bossUber), st.bossUber > 0 ? 'is-boss' : '');
      addMetric(d.statPlayers, String(st.uniquePlayers), '');

      // Row 2: Clickable category breakdown chips (from full history so user can switch cleanly)
      const chipsRow = el('div', 'df-stat-chips');
      const sortedCats = [...allSt.byCat.entries()].sort((a, b) => b[1] - a[1]);
      for (const [catKey, cnt] of sortedCats) {
        const active = filters.category === catKey;
        const chip = el('button', 'df-stat-chip df-chip-cat-' + catKey + (active ? ' is-active' : ''), null, { type: 'button' });
        chip.append(el('span', '', d.cats[catKey] || catKey), el('strong', '', String(cnt)));
        chip.setAttribute('aria-pressed', String(active));
        chip.onclick = () => {
          filters.category = filters.category === catKey ? '' : catKey;
          catSel.value = filters.category;
          renderAll();
        };
        chipsRow.append(chip);
      }

      // Row 3: Rarest finds + Top players (compact 2-col strip)
      const highlights = el('div', 'df-stats-highlights');

      const rareBox = el('div', 'df-hi-box');
      rareBox.append(el('div', 'df-hi-lbl', d.rarestTitle));
      const rareList = el('div', 'df-hi-items');
      if (st.rarest.length === 0) {
        rareList.append(el('span', 'df-hi-empty', '—'));
      } else {
        for (const entry of st.rarest) {
          const item = entry.item;
          const cnt = entry.count || 1;
          const tone = resolveVisualTone(item);
          const pill = el('button', 'df-hi-pill df-tone-' + tone, null, { type: 'button' });
          pill.append(el('span', 'df-hi-name', item.itemName));
          if (cnt > 1) pill.append(el('strong', 'df-hi-cnt', '×' + cnt));
          else if (item.tier && !isUnidMasked(item)) pill.append(el('small', '', item.tier));
          pill.onclick = () => {
            expandedIds.add(item.id);
            renderList();
            const target = listWrap.querySelector('[data-df-id="' + CSS.escape(item.id) + '"]');
            if (target) target.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
          };
          rareList.append(pill);
        }
      }
      rareBox.append(rareList);

      const playersBox = el('div', 'df-hi-box');
      playersBox.append(el('div', 'df-hi-lbl', d.topPlayersTitle));
      const plList = el('div', 'df-hi-items');
      if (st.topPlayers.length === 0) {
        plList.append(el('span', 'df-hi-empty', '—'));
      } else {
        for (const [name, cnt] of st.topPlayers) {
          const active = filters.query.trim().toLowerCase() === name.toLowerCase();
          const pill = el('button', 'df-hi-player' + (active ? ' is-active' : ''), null, { type: 'button' });
          pill.append(el('span', '', name), el('strong', '', String(cnt)));
          pill.onclick = () => {
            filters.query = active ? '' : name;
            searchInp.value = filters.query;
            renderAll();
          };
          plList.append(pill);
        }
      }
      playersBox.append(plList);

      highlights.append(rareBox, playersBox);
      statsBody.append(metrics);
      if (sortedCats.length > 0) statsBody.append(chipsRow);
      statsBody.append(highlights);
    }

    function renderList() {
      const d = dict(lang);
      const filtered = filterEntries(allEntries, filters, isAdmin);
      btnResetFlt.hidden = !hasActiveFilters();
      renderStats(filtered);

      if (typeof opts.onCountChange === 'function') {
        opts.onCountChange(filtered.length, totalCount);
      }

      if (filtered.length === 0) {
        const msg = typeof opts.emptyMessage === 'function'
          ? opts.emptyMessage(hasActiveFilters(), totalCount)
          : '';
        listWrap.replaceChildren(el('div', 'df-empty', msg));
        return;
      }

      const listEl = el('div', 'df-list df-mode-' + mode);
      const iconSize = mode === 'detailed' ? 36 : 30;

      for (const e of filtered) {
        const tone = resolveVisualTone(e);
        const isOpen = mode === 'detailed' || expandedIds.has(e.id);
        const isFresh = freshIds.has(e.id);

        const card = el('div', 'df-entry df-tone-' + tone
          + (isOpen ? ' is-open' : '')
          + (isFresh ? ' is-fresh' : '')
          + (isAdmin && e.shadowBanned ? ' is-shadow' : ''));
        card.dataset.dfId = e.id;
        card.dataset.dfTone = tone;
        card.dataset.dfCat = e.category || 'unique';

        const rowBtn = el('div', 'df-row');
        rowBtn.setAttribute('role', 'button');
        rowBtn.setAttribute('tabindex', '0');
        rowBtn.setAttribute('aria-expanded', String(isOpen));
        rowBtn.setAttribute('aria-description', isOpen ? d.collapseAria : d.expandAria);

        const icoNode = buildIconNode(e.iconArt, tone, iconSize, e);

        const main = el('div', 'df-row-main');
        const top = el('div', 'df-row-top');

        const catBadge = el('span', 'df-cat-badge df-badge-' + tone, d.cats[e.category] || e.category || 'Unique');
        const nameEl = el('strong', 'df-item-name df-name-' + tone, e.itemName || e.baseType || 'Item');
        top.append(catBadge, nameEl);

        if (e.baseType && e.baseType !== e.itemName) {
          const baseDisp = (e.category === 'mtx' || e.category === 'mystery_box')
            ? localizeMtxBaseType(e.baseType, lang)
            : e.baseType;
          top.append(el('span', 'df-base', baseDisp));
        }

        const tagsNode = buildTagPills(e, d, isAdmin);
        if (tagsNode.childNodes.length > 0) top.append(tagsNode);

        if (e.links >= 6 && e.sockets) {
          const miniSock = buildSocketsNode(e.sockets, true);
          if (miniSock) top.append(miniSock);
        }

        const meta = el('div', 'df-row-meta');
        const srcKey = e.source || 'unknown';
        const cleanDetail = localizeSourceDetail(e.sourceDetail, lang);
        if (srcKey !== 'unknown' || cleanDetail) {
          const srcLabel = d.sources[srcKey] || srcKey;
          const srcChip = el('span', 'df-src-chip df-src-' + srcKey, cleanDetail ? srcLabel + ': ' + cleanDetail : srcLabel);
          meta.append(srcChip);
        }

        const playerSpan = el('span', 'df-player', e.character || 'Exile');
        if (isAdmin && e.account) {
          playerSpan.append(el('span', 'df-acc', ' (' + e.account + ')'));
        }
        meta.append(playerSpan, el('span', 'df-sep', '·'));

        const areaTxt = (e.areaName || 'Wraeclast') + (e.areaLevel > 0 ? ' · ' + d.areaLvlShort(e.areaLevel) : '');
        meta.append(el('span', 'df-area', areaTxt), el('span', 'df-sep', '·'));
        meta.append(el('span', 'df-league', e.league || 'Standard'));
        if (e.itemLevel > 0 && mode === 'compact') {
          meta.append(el('span', 'df-sep', '·'), el('span', 'df-ilvl', d.ilvlShort(e.itemLevel)));
        }

        main.append(top, meta);

        const right = el('div', 'df-row-right');
        const timeEl = el('div', 'df-row-time', formatRelativeTime(e.timestampUtc, lang));
        timeEl.title = formatUtcTime(e.timestampUtc);
        const chev = el('span', 'df-chev', isOpen ? '▴' : '▾');
        chev.setAttribute('aria-hidden', 'true');
        right.append(timeEl, chev);

        rowBtn.append(icoNode, main, right);

        const toggleRow = () => {
          if (mode === 'detailed') return;
          if (expandedIds.has(e.id)) expandedIds.delete(e.id);
          else expandedIds.add(e.id);
          renderList();
          listWrap.querySelector('[data-df-id="' + CSS.escape(e.id) + '"] .df-row')?.focus({ preventScroll: true });
        };
        rowBtn.onclick = toggleRow;
        rowBtn.onkeydown = ev => {
          if (ev.key === 'Enter' || ev.key === ' ') {
            ev.preventDefault();
            toggleRow();
          }
        };

        card.append(rowBtn);
        if (isOpen) {
          card.append(buildDetailCard(e, d, lang));
        }
        listEl.append(card);
      }

      listWrap.replaceChildren(listEl);
    }

    function renderAll() {
      syncSelectOptions();
      renderList();
    }

    function isScrolledDown() {
      const scroller = listWrap.querySelector('.df-list');
      if (scroller && (scroller.scrollTop > 48 || scroller.contains(document.activeElement))) return true;
      if (scroller?.getBoundingClientRect && scroller.getBoundingClientRect().top < -48) return true;
      return false;
    }

    function applyData(entries, leagues, total, isLivePoll) {
      const incoming = Array.isArray(entries) ? entries : [];
      const nextLeagues = Array.isArray(leagues) ? leagues : allLeagues;
      const nextTotal = typeof total === 'number' ? total : incoming.length;

      let newCount = 0;
      const incomingFresh = new Set();
      if (isLivePoll && knownIds.size > 0) {
        for (const e of incoming) {
          if (e && e.id && !knownIds.has(e.id)) {
            newCount++;
            incomingFresh.add(e.id);
          }
        }
      }

      if (isLivePoll && newCount > 0 && isScrolledDown()) {
        pendingPayload = { entries: incoming, leagues: nextLeagues, total: nextTotal, fresh: incomingFresh };
        newBanner.textContent = dict(lang).newDropsBanner(newCount);
        newBanner.hidden = false;
        return;
      }

      pendingPayload = null;
      newBanner.hidden = true;
      allEntries = incoming;
      allLeagues = nextLeagues;
      totalCount = nextTotal;
      knownIds = new Set(incoming.map(x => x && x.id).filter(Boolean));
      freshIds = incomingFresh;
      renderAll();

      if (incomingFresh.size > 0) {
        setTimeout(() => {
          freshIds.clear();
          listWrap.querySelectorAll('.df-entry.is-fresh').forEach(n => n.classList.remove('is-fresh'));
        }, 3200);
      }
    }

    // Wire interactive events once
    catSel.onchange = () => { filters.category = catSel.value; renderList(); };
    tierSel.onchange = () => { filters.tier = tierSel.value; renderList(); };
    srcSel.onchange = () => { filters.source = srcSel.value; renderList(); };
    lgSel.onchange = () => {
      filters.league = lgSel.value;
      writePref(prefPrefix + 'league', filters.league);
      renderList();
    };
    periodSel.onchange = () => { filters.period = periodSel.value; renderList(); };
    let searchDebounce = null;
    searchInp.oninput = () => {
      filters.query = searchInp.value;
      clearTimeout(searchDebounce);
      searchDebounce = setTimeout(() => renderList(), 120);
    };
    btnCompact.onclick = () => {
      if (mode === 'compact') return;
      mode = 'compact';
      writePref(prefPrefix + 'mode', mode);
      renderAll();
    };
    btnDetailed.onclick = () => {
      if (mode === 'detailed') return;
      mode = 'detailed';
      writePref(prefPrefix + 'mode', mode);
      renderAll();
    };
    btnResetFlt.onclick = () => {
      filters.category = '';
      filters.tier = '';
      filters.source = '';
      filters.league = '';
      filters.period = '';
      filters.query = '';
      writePref(prefPrefix + 'league', '');
      renderAll();
    };
    statsToggleBtn.onclick = () => {
      statsOpen = !statsOpen;
      writePref(prefPrefix + 'stats', statsOpen ? '1' : '0');
      renderAll();
    };
    newBanner.onclick = () => {
      if (!pendingPayload) return;
      const p = pendingPayload;
      pendingPayload = null;
      newBanner.hidden = true;
      allEntries = p.entries;
      allLeagues = p.leagues;
      totalCount = p.total;
      knownIds = new Set(p.entries.map(x => x && x.id).filter(Boolean));
      freshIds = p.fresh;
      renderAll();
      const scroller = listWrap.querySelector('.df-list');
      if (scroller) scroller.scrollTo({ top: 0, behavior: 'smooth' });
      setTimeout(() => {
        freshIds.clear();
        listWrap.querySelectorAll('.df-entry.is-fresh').forEach(n => n.classList.remove('is-fresh'));
      }, 3200);
    };

    syncSelectOptions();

    return {
      el: root,
      setLang(nextLang) {
        lang = nextLang === 'en' ? 'en' : 'ru';
        if (pendingPayload) newBanner.textContent = dict(lang).newDropsBanner(pendingPayload.fresh.size);
        renderAll();
      },
      setData(entries, leagues, total, isLivePoll) {
        applyData(entries, leagues, total, !!isLivePoll);
      },
      reveal(id) {
        if (!id || !allEntries.some(e => e.id === id)) return false;
        expandedIds.add(id);
        const find = () => listWrap.querySelector('[data-df-id="' + CSS.escape(id) + '"] .df-row');
        if (!find()) {
          Object.assign(filters, { category: '', tier: '', source: '', league: '', period: '', query: '' });
        }
        renderAll();
        const row = find();
        row?.focus({ preventScroll: true });
        row?.scrollIntoView({ block: 'center' });
        return !!row;
      },
      setEmpty(message) {
        pendingPayload = null;
        newBanner.hidden = true;
        statsBody.replaceChildren();
        listWrap.replaceChildren(el('div', 'df-empty', message));
      },
      clear() {
        clearTimeout(searchDebounce);
        allEntries = [];
        totalCount = 0;
        knownIds.clear();
        freshIds.clear();
        expandedIds.clear();
        pendingPayload = null;
        newBanner.hidden = true;
        renderAll();
      },
      destroy() {
        clearTimeout(searchDebounce);
      },
    };
  }

  return {
    el,
    dict,
    resolveVisualTone,
    isMirrorJackpot,
    isTopJackpot,
    formatRelativeTime,
    formatUtcTime,
    buildSocketsNode,
    createFeedController,
  };
})();
