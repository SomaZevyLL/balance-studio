// Local art only. Never infer a hidden item's identity from its name or stats.
window.bsSprites = (() => {
  'use strict';
  const glyphs = {
    "item": "m12 2 9 8-9 12-9-12Zm-9 8h18m-9-8-4 8 4 12 4-12Z",
    "gem": "m12 2 9 5v10l-9 5-9-5V7ZM3 7l9 5 9-5m-9 5v10",
    "currency": "M12 2a10 10 0 1 0 0 20 10 10 0 1 0 0-20m0 4 5 6-5 6-5-6Z",
    "unique": "m3 7 5 4 4-8 4 8 5-4-2 11H5Zm3 14h12",
    "card": "M5 2h14v20H5Zm3 13 4-7 4 7Zm0 3h8",
    "search": "M10 3a7 7 0 1 0 0 14 7 7 0 1 0 0-14m6 13 5 5",
    "close": "m5 5 14 14m0-14L5 19",
    "menu": "M3 5h18M3 12h18M3 19h18",
    "arrow": "M3 12h18m-7-7 7 7-7 7",
    "chevron": "m5 9 7 7 7-7",
    "star": "m12 2 3 6 7 1-5 5 1 7-6-3-6 3 1-7-5-5 7-1Z",
    "eclipse": "M12 4a8 8 0 1 0 0 16 8 8 0 0 0 0-16m0-3v2m0 18v2M1 12h2m18 0h2M4 4l1 1m14 14 1 1M19 5l1-1M4 20l1-1",
    "atlas": "M12 2 3 16 20 6l-8 16-9-6M20 6l-8-4m0 0v20",
    "chronicle": "M2 4h6q4 0 4 4 0-4 4-4h6v15h-6q-4 0-4 3 0-3-4-3H2Zm10 4v14",
    "ladder": "M2 21h20M4 19V9h4v10m2 0V3h4v16m2 0v-6h4v6",
    "dropfeed": "M2 12h5l3-9 4 18 3-9h5",
    "mirage": "M3 14q4-8 9-2t9-2M3 19q4-8 9-2t9-2M12 2v6M9 5h6",
    "home": "M2 11 12 2l10 9m-17-2v12h5v-7h4v7h5V9",
    "more": "M4 11h2v2H4Zm7 0h2v2h-2Zm7 0h2v2h-2Z",
    "check": "m4 12 5 5L20 6",
    "edit": "M4 16 16 4l4 4L8 20H4Zm9-9 4 4",
    "undo": "m10 5-7 7 7 7m-7-7h12q6 0 6 6",
    "save": "M4 3h13l4 4v14H4Zm4 0v6h8V3M8 21v-8h9v8"
  };
  const base = 'Art/2DItems/';
  const portraits = 'Art/2DArt/UIImages/Common/Icon';
  const classes = {
    marauder: 'Str', ranger: 'Dex', witch: 'Int', templar: 'StrInt', duelist: 'StrDex',
    shadow: 'DexInt', scion: 'StrDexInt'
  };
  const ascendancies = new Map();
  for (const [base, names] of Object.entries({
    Str: ['Juggernaut', 'Berserker', 'Chieftain'], Dex: ['Deadeye', 'Raider', 'Pathfinder'],
    Int: ['Necromancer', 'Occultist', 'Elementalist'], StrInt: ['Inquisitor', 'Hierophant', 'Guardian'],
    StrDex: ['Slayer', 'Gladiator', 'Champion'], DexInt: ['Assassin', 'Saboteur', 'Trickster'],
    StrDexInt: ['Ascendant', 'Luminary', 'Reliquarian']
  })) for (const name of names) ascendancies.set(name.toLowerCase(), base + '_' + name);
  const leagues = {
    faridun: 'Currency/Faridun/WishCurrencyItem', deepwater: 'Currency/Deepwater/MessageInABottleItem',
    vaal_side: 'Currency/CurrencyVaal', wildwood: 'Currency/Necropolis/AllflameWildwood',
    allflame_embers: 'Currency/Necropolis/AllflameGold', labyrinth: 'Maps/Labyrinth',
    synthesis: 'Maps/SynthesisUberCortex', atlas_endgame: 'Maps/UberBossKeyMaven'
  };
  const scarabs = {
    global_maps: 'maps', strongbox: 'strongboxes', shrine: 'domination', bestiary: 'beasts',
    harbinger: 'harbingers', mercenary: 'mercenaries', delve: 'sulphite'
  };
  const category = {
    gem: 'Gems/Fireball', unique: 'Belts/InjectorBelt', currency: 'Currency/CurrencyModValues',
    card: 'Divination/InventoryIcon', mirage: 'Currency/Faridun/WishCurrencyItem',
    wish: 'Currency/Faridun/CorruptedWishCurrencyItem', reward: 'Currency/Faridun/FaridunBossKey',
    maps: 'Maps/Labyrinth', reroll: 'Currency/CurrencyRerollRare', mirror: 'Currency/CurrencyDuplicate',
    passive: 'Currency/CurrencyPassiveSkillRefund', boss: 'Maps/UberBossKeyMaven'
  };
  const slug = value => String(value || '').toLowerCase().replace(/[^a-z0-9]/g, '');
  function leagueArt(id) {
    if (Object.hasOwn(leagues, id)) return base + leagues[id];
    const key = Object.hasOwn(scarabs, id) ? scarabs[id] : id;
    return /^(?:abyss|anarchy|beasts|betrayal|beyond|blight|breach|delirium|domination|essence|expedition|harbingers|harvest|incursion|legion|maps|mercenaries|ritual|settlers|strongboxes|sulphite|torment|ultimatum)$/.test(key)
      ? base + 'Currency/Scarabs/NormalScarab' + key : '';
  }
  function classArt(character) {
    const asc = slug(character.ascendancyName);
    const key = ascendancies.get(asc) || classes[slug(character.className)];
    return typeof key === 'string' ? portraits + key : '';
  }
  function url(art) {
    if (typeof art !== 'string' || art.length > 220 || !/^Art\/(?:2DItems|2DArt)(?:\/[A-Za-z0-9_-]+)+$/.test(art)) return '';
    return '/api/portal/icon?art=' + encodeURIComponent(art) + '&v=4&fallback=1';
  }
  function glyph(kind = 'item', size = 20) {
    const ns = 'http://www.w3.org/2000/svg';
    const svg = document.createElementNS(ns, 'svg');
    for (const [key, value] of Object.entries({ viewBox: '0 0 24 24', width: size, height: size,
      fill: 'none', stroke: 'currentColor', 'stroke-linejoin': 'round', 'stroke-linecap': 'round',
      'stroke-width': 1.65, 'aria-hidden': 'true', focusable: 'false' })) svg.setAttribute(key, value);
    const path = document.createElementNS(ns, 'path');
    path.setAttribute('d', Object.hasOwn(glyphs, kind) ? glyphs[kind] : glyphs.item);
    svg.append(path);
    return svg;
  }
  function image(art, { kind = 'item', size = 32, cls = '', fallback, nav } = {}) {
    const src = nav && /^[a-z]+$/.test(nav) ? '/icons/nav/' + nav + '.png' : url(art);
    const replacement = () => fallback?.() || glyph(kind, size);
    if (!src) return replacement();
    const img = document.createElement('img');
    img.className = cls;
    img.alt = '';
    img.loading = 'lazy';
    img.decoding = 'async';
    img.width = img.height = size;
    img.dataset.kind = kind;
    img.addEventListener('error', () => img.replaceWith(replacement()), { once: true });
    img.src = src;
    return img;
  }
  function frame(art, options = {}) {
    const { kind = 'item', size = 32, tier = '' } = options;
    const box = document.createElement('span');
    box.className = 'bs-sprite';
    box.setAttribute('aria-hidden', 'true');
    box.dataset.kind = kind;
    box.style.setProperty('--sprite-size', size + 'px');
    if (/^T[0-6]$/i.test(tier)) box.dataset.tier = tier.toLowerCase();
    box.append(image(art, options));
    return box;
  }
  function token(name, size, kind = name) {
    return frame(category[name] ? base + category[name] : '', { size, kind });
  }
  return Object.freeze({ classArt, leagueArt, glyph, frame, image, token, url });
})();
