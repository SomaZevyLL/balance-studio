// Shared by the player inspector and the standalone, self-contained patch journal.
// Live views create DOM elements. Only explicit document exports serialize markup.
const bsDom = (() => {
  'use strict';
  // All three documents include inline SVG artwork before their classic scripts.
  const ns = typeof document === 'undefined' ? null : document.querySelector('svg')?.namespaceURI;
  const svgTags = new Set(['svg', 'path', 'rect', 'g', 'circle', 'line', 'polyline', 'polygon', 'ellipse']);
  const attributes = props => Object.entries(typeof props === 'string' ? { class: props } : props || {})
    .filter(([, value]) => value !== false && value != null)
    .map(([key, value]) => [key, value === true ? '' : String(value)]);
  const children = kids => kids.flat(Infinity).filter(k => k !== false && k != null && k !== '');
  function el(tag, props, ...kids) {
    const element = svgTags.has(tag) ? document.createElementNS(ns, tag) : document.createElement(tag);
    for (const [key, value] of attributes(props)) element.setAttribute(key, value);
    element.append(...children(kids));
    return element;
  }

  // Keep the original string-returning report APIs for embedded/offline consumers.
  // Only elements made by this factory may contribute markup. All data is escaped.
  const encode = value => String(value).replaceAll('&', '&amp;').replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;').replaceAll('"', '&quot;').replaceAll("'", '&#39;');
  class Fragment {
    constructor(text) { this.text = text; }
    toString() { return this.text; }
  }
  function html(tag, props, ...kids) {
    const attrs = attributes(props).map(([key, value]) => ' ' + key + '="' + encode(value) + '"').join('');
    const start = '<' + tag + attrs + '>';
    if (['img', 'input', 'br', 'hr'].includes(tag)) return new Fragment(start);
    const body = children(kids).map(v => v instanceof Fragment ? v.text : encode(v)).join('');
    return new Fragment(start + body + '</' + tag + '>');
  }
  return Object.freeze({ el, html });
})();
