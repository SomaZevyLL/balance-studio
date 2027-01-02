// Small groups inside existing admin forms. Their parent owns loading, drafts and saving.
const adminOptions = (() => {
  const { node } = window.bsUI;
  const tr = pair => pair[lang === 'ru' ? 0 : 1];
  function field({ id, key, label, min, max, step = 1, base }, config) {
    const text = tr(label);
    const input = node('input');
    input.id = id;
    if (min == null) {
      Object.assign(input, { type: 'checkbox', className: 'bs-toggle', checked: !!config[key] });
      return node('label', 'chk-label', input, node('span', '', text));
    }
    Object.assign(input, { type: 'number', min, max, step, required: true, value: config[key] ?? base });
    input.dataset.stat = text;
    return node('label', 'ad-option-value', node('span', '', text,
      node('small', 'muted', min + ' – ' + max)), input);
  }

  function draw(host, groups, config) {
    host.replaceChildren(...groups.map(({ title, art, hint, fields }) => {
      const sprite = window.bsSprites.frame(art, { kind: 'item', size: 28 });
      return node('fieldset', 'ad-option-group',
        node('legend', '', sprite, tr(title)),
        node('div', 'ad-option-fields', ...fields.map(spec => field(spec, config))),
        hint && node('div', 'bsu-param-hint', tr(hint)));
    }));
  }

  function read(groups) {
    const values = {};
    for (const { fields } of groups) for (const { id, key, min, base } of fields) {
      const input = document.getElementById(id);
      values[key] = min == null ? !!input?.checked : input?.valueAsNumber ?? base;
    }
    return values;
  }
  return { draw, read };
})();
