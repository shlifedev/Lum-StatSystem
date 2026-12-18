import { api } from './main.mjs';
const $ = (id) => document.getElementById(id),
  q = (s) => document.querySelector(s);
const box = $('viewport'),
  plane = $('plane'),
  modal = $('modal'),
  menu = $('menu');
const fmt = (s, ...a) => s.replace(/\{(\d+)\}/g, (_, i) => a[i] ?? '');
const clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v)),
  int = (v) => clamp(Math.trunc(+v || 0), -2147483648, 2147483647);
const at = (e, x, y) => Object.assign(e.style, { left: x + 'px', top: y + 'px' });
function el(tag, parent, cls = '', text) {
  const e = document.createElement(tag);
  e.className = cls;
  if (text != null) e.textContent = text;
  parent.append(e);
  return e;
}
function button(parent, cls, text, click, title = text) {
  const b = el('button', parent, cls, text);
  b.type = 'button';
  b.title = title;
  b.onclick = click;
  return b;
}
function svg(tag, parent, attrs) {
  const e = document.createElementNS('http://www.w3.org/2000/svg', tag);
  for (const [key, v] of Object.entries(attrs)) e.setAttribute(key, v);
  parent.append(e);
  return e;
}
function icon(b, path, title) {
  b.replaceChildren();
  b.title = title;
  b.setAttribute('aria-label', title);
  svg('path', svg('svg', b, { viewBox: '0 0 18 18', 'aria-hidden': true }), { d: path });
}
function active(id, yes) {
  $(id).classList.toggle('selected', yes);
  $(id).setAttribute('aria-pressed', String(yes));
}
function field(parent, label, value, type = 'number') {
  const l = el('label', parent);
  el('span', l, '', label);
  const f = el(type === 'select' ? 'select' : 'input', l);
  if (type !== 'select') f.type = type;
  if (type === 'number') f.step = g.Integer ? '1' : 'any';
  f.value = value;
  f.required = true;
  return f;
}
const colors = ['#ff878d', '#81e4bf', '#ffbe77', '#91c7f5', '#d8d382'];
const locales = ['en', 'ko', 'ja', 'zh-Hans', 'zh-Hant'],
  flags = ['🇬🇧', '🇰🇷', '🇯🇵', '🇨🇳', '🇹🇼'];
const url = new URL(document.location.href);
let preference = url.searchParams.get('lang');
try {
  preference ??= localStorage.getItem('lumera.lang');
} catch {
  /* Storage can be disabled. */
}
let lang = locales.indexOf(preference || navigator.language.split('-')[0]);
if (lang < 0)
  lang = /^zh-(Hant|TW|HK|MO)/i.test(navigator.language) ? 4 : navigator.language.startsWith('zh') ? 3 : 0;
['English', '한국어', '日本語', '简体中文', '繁體中文'].forEach((s, i) =>
  $('language').add(new Option(flags[i] + ' ' + s, i)),
);
let labels,
  t,
  g,
  nodes,
  edges,
  selection = '',
  source = 0,
  scope = 0,
  vertical = false,
  ids = false,
  groups = false,
  expanded = null,
  analysis = false;
let panX = 0,
  panY = 0,
  scale = 1,
  fitted = true,
  drag = null,
  bounds,
  layouts = new Map(),
  cards = new Map(),
  folded = new Set();
let pair = 0,
  gain = false,
  series,
  baseline,
  rangeStart,
  rangeEnd;
function translate() {
  labels = JSON.parse(api.Language(lang));
  t = labels.Text;
  document.documentElement.lang = locales[lang];
  document.title = t.WindowTitle + ' · Lumera StatSystem';
  $('language').value = lang;
  q('#flag span').textContent = flags[lang];
  $('flag').title = t.LanguageLabel;
  $('language').setAttribute('aria-label', t.LanguageLabel);
  $('source').replaceChildren(...labels.Sources.map((s, i) => new Option(s, i)));
  $('source').value = source;
  $('source').title = t.SourceTooltip;
  $('source').setAttribute('aria-label', t.SourceTooltip);
  $('search').setAttribute('aria-label', t.StatsButton);
  for (const id of ['overview', 'groups', 'curve', 'gain']) {
    const name = id[0].toUpperCase() + id.slice(1);
    $(id).textContent = t[name + 'Button'] || t[name];
    $(id).title = t[name + 'Tooltip'] || t[name + 'Hint'] || $(id).textContent;
  }
  icon(
    $('nodes'),
    'M2 7h5v5H2z M12 2h4v5h-4z M12 12h4v4h-4z M7 9.5h2.5 M9.5 4.5v10 M9.5 4.5H12 M9.5 14H12',
    t.Nodes + ' (G)',
  );
  icon($('analysis'), 'M2 2v14h14 M5 12l4-5 3 2 4-6', t.Analysis + ' (G)');
  icon($('list'), 'M1.5 2.5h15v13h-15z M6.5 3v12 M4 5v8', t.StatsTooltip);
  $('original').textContent = t.ViewButton;
  $('original').title = t.OriginalTooltip;
  $('simulation').textContent = t.SimulationButton;
  $('simulation').title = t.SimulationTooltip;
  icon($('reset'), 'M6 2L2 6l4 4 M2 6h9a5 5 0 0 1 0 10H6', t.ResetTitle);
  icon($('fit'), 'M2 7V2h5 M11 2h5v5 M16 11v5h-5 M7 16H2v-5', t.FitButton);
  $('fit').title += '\n' + t.FitTooltip;
  icon($('reload'), 'M15 7a6.3 6.3 0 1 0 0 4 M15 2v5h-5', t.ReloadButton);
  $('reload').title += '\n' + t.ReloadTooltip;
  icon($('order'), 'M2 4h7 M2 9h5 M2 14h3 M13 2v13m-3-3 3 3 3-3', t.OrderTooltip);
  icon($('arrange'), 'M2 2h5v5H2z M11 2h5v5h-5z M2 11h5v5H2z M11 11h5v5h-5z', t.ArrangeButton);
  $('ids').title = t.FormulaIdsTooltip;
  $('zoom').title = t.ZoomResetTooltip;
  $('minus').title = t.ZoomOutTooltip;
  $('plus').title = t.ZoomInTooltip;
  q('#notice b').textContent = t.NoticeTitle;
  q('#notice span').textContent = t.NoticeBody;
  q('#comparison span').textContent = t.Compare;
  $('empty').textContent = t.NoLinks;
  $('range-title').textContent = t.InputRange;
  $('per-title').textContent = t.FieldPer;
}
function snapshot() {
  g = JSON.parse(api.Snapshot(selection, ids));
  nodes = new Map();
  for (const n of g.Nodes) {
    n.id = n.Def.Id;
    n.name = n.Def.Name;
    n.category = n.Def.Category;
    n.tint = n.Temporary ? '#cdafff' : colors[n.Index % 5];
    n.inputs = [];
    n.outputs = [];
    nodes.set(n.id, n);
  }
  edges = g.Edges.map((e, index) => {
    const a = nodes.get(e.From),
      b = nodes.get(e.To);
    e.index = index;
    e.row = b.inputs.length;
    a.outputs.push(e);
    b.inputs.push(e);
    return e;
  });
  if (!nodes.get(selection)?.Visible) selection = g.Focus || g.First;
}
function render(refit = false) {
  snapshot();
  active('nodes', !analysis);
  active('analysis', analysis);
  document.body.classList.toggle('simulating', g.Simulation);
  active('original', !g.Simulation);
  active('simulation', g.Simulation);
  active('ids', ids);
  active('groups', groups);
  active('overview', !groups);
  active('list', !q('aside').hidden);
  $('reset').hidden = !g.Simulation;
  $('notice').hidden = !g.Simulation || analysis;
  $('workspace').hidden = analysis;
  $('list').hidden = analysis;
  $('tools').hidden = analysis;
  $('charts').hidden = !analysis;
  $('arrange').disabled = $('ids').disabled = groups;
  icon(
    $('direction'),
    vertical ? 'M3 2h12 M3 16h12 M9 5v8m-3-3 3 3 3-3' : 'M2 3v12 M16 3v12 M5 9h8m-3-3 3 3-3 3',
    vertical ? t.SwitchToHorizontalTooltip : t.SwitchToVerticalTooltip,
  );
  if (analysis) {
    chart();
    return;
  }
  sidebar();
  details();
  draw(refit);
}
function details() {
  $('inspect').hidden = groups;
  if (groups) {
    $('status').textContent =
      t.Groups +
      ' · ' +
      categories().size +
      '    ' +
      t.StatsButton +
      ' · ' +
      nodes.size +
      '     ' +
      t.GroupsHint;
    return;
  }
  const d = nodes.get(selection).Def;
  $('details').textContent = fmt(
    t.DetailsFormat,
    d.Name,
    d.Id,
    d.DefaultValue,
    d.MinValue,
    d.MaxValue ?? '∞',
  );
  for (const [id, name, count, on] of [
    ['incoming', t.InputsButton, g.Inputs, g.Incoming],
    ['outgoing', t.OutputsButton, g.Outputs, g.Outgoing],
  ]) {
    $(id).textContent = name + ' ' + count;
    $(id).disabled = !count && !on;
    active(id, on);
    $(id).title = on ? t.ShowDirectLinksOnlyTooltip : name;
  }
  let title = t.Overview;
  if (g.Focus) {
    let label =
      scope === 2
        ? t.ScopeIncomingFormat
        : scope === 3
          ? t.ScopeOutgoingFormat
          : g.Nodes.some((n) => n.Depth > 1)
            ? t.ScopeExpandedFormat
            : g.Nodes.filter((n) => n.Visible).length === 1
              ? t.ScopeNoLinksFormat
              : t.ScopeDirectLinksFormat;
    title = fmt(label, nodes.get(g.Focus).name);
  }
  $('status').textContent = fmt(
    g.Simulation ? t.StatusSimulationFormat : t.StatusReadOnlyFormat,
    title,
    labels.Sources[source],
  );
}
function categories() {
  const out = new Map();
  for (const n of nodes.values()) {
    if (!out.has(n.category)) out.set(n.category, []);
    out.get(n.category).push(n);
  }
  return out;
}
function sidebar() {
  const list = $('stats'),
    query = $('search').value.toLowerCase().trim(),
    scroll = list.scrollTop;
  list.replaceChildren();
  for (const [key, all] of categories()) {
    const members = all.filter((n) => (n.name + ' ' + n.id).toLowerCase().includes(query));
    if (!members.length) continue;
    const closed = !query && folded.has(key);
    const line = el('div', list, 'category' + (closed ? ' closed' : ''));
    const fold = button(
      line,
      '',
      key || t.Uncategorized,
      () => {
        closed ? folded.delete(key) : folded.add(key);
        sidebar();
      },
      t.FoldCategoryTooltip,
    );
    fold.disabled = !!query;
    fold.setAttribute('aria-expanded', !closed);
    icon(
      button(line, '', '', () => showGroups(groups && expanded === key ? null : key)),
      'M3 3h9v9H3z M6 15h9V6',
      t.GroupsHint,
    );
    if (closed) continue;
    for (const n of members)
      button(
        list,
        'entry' + (n.id === g.Focus ? ' selected' : ''),
        (n.Temporary ? t.TempPrefix : '') + n.name,
        () => browse(n.id),
        fmt(g.Simulation ? t.ScopeExpandedFormat : t.ShowDirectLinksTooltipFormat, n.id),
      );
  }
  if (!list.children.length) el('p', list, '', t.NoMatchingStats);
  list.scrollTop = scroll;
}
function browse(id = '', s = 0) {
  groups = false;
  expanded = null;
  scope = s;
  api.Focus(id, s);
  if (id) selection = id;
  render(true);
  q('#stats .selected')?.scrollIntoView({ block: 'nearest' });
}
function showGroups(key = null) {
  groups = true;
  expanded = key;
  api.Focus('', 0);
  scope = 0;
  render(true);
}
function select(id) {
  if (id === selection) return;
  selection = id;
  snapshot();
  details();
  for (const [key, card] of cards) card.el.classList.toggle('chosen', key === id);
}
function layoutKey() {
  return JSON.stringify([g.Simulation, vertical, g.Focus, scope]);
}
function positions() {
  const key = layoutKey();
  if (!layouts.has(key)) layouts.set(key, new Map());
  return layouts.get(key);
}
function inputValue(n, value) {
  try {
    api.SetInput(n.id, g.Integer ? int(value) : Number(value));
    render();
  } catch (error) {
    $('status').textContent = error.message;
  }
}
function formula(n, parent) {
  if (g.Simulation) {
    parent.textContent = n.Breakdown;
    return;
  }
  const text = (s) => parent.append(document.createTextNode(s));
  const label = (e) => (ids ? e.From : nodes.get(e.From).name);
  const percent = n.inputs.filter((e) => e.Op === 1);
  const multiply = n.inputs.filter((e) => e.Op === 2);
  const grouped = percent.length || multiply.length;
  text((grouped ? '(' : '') + t.Base);
  if (n.Formula)
    text(
      ' + ' +
        n.Formula +
        '(' +
        n.inputs
          .filter((e) => e.Op < 0)
          .map(label)
          .join(', ') +
        ')',
    );
  function term(e) {
    const s = g.Integer && e.Per === 1 ? label(e) : 'trunc(' + label(e) + ' ÷ ' + e.Per + ')';
    text(e.Op > 2 ? ' → ' : e.Amount < 0 ? ' − ' : ' + ');
    const part =
      e.Op > 2
        ? labels.Ops[e.Op] + '(' + s + ' × ' + e.Amount + ')'
        : s + ' × ' + Math.abs(e.Amount) + (e.Op === 1 || e.Op === 2 ? '%' : '');
    el('span', parent, '', part).style.color = nodes.get(e.From).tint;
  }
  n.inputs.filter((e) => e.Op === 0).forEach(term);
  if (grouped) text(')');
  if (percent.length) {
    text(' × (1');
    percent.forEach(term);
    text(')');
  }
  for (const edge of multiply) {
    text(' × (1');
    term(edge);
    text(')');
  }
  n.inputs.filter((e) => e.Op > 2).forEach(term);
}
function makeNode(n) {
  const derived = !!n.inputs.length,
    width = derived ? 244 : 194;
  const node = el(
    'div',
    $('cards'),
    'node' + (n.id === selection ? ' chosen' : '') + (n.id === g.Focus ? ' focused' : ''),
  );
  node.dataset.key = n.id;
  node.style.width = width + 'px';
  node.style.setProperty('--tint', n.tint);
  let extra = 0;
  if (derived) {
    const f = el('div', node, 'formula');
    formula(n, f);
    f.title = f.textContent;
    extra = Math.max(vertical && g.Simulation ? 40 : 54, f.offsetHeight + (vertical ? 0 : 9));
    if (vertical) f.style.minHeight = extra + 'px';
  }
  const header = el('div', node, 'head'),
    title = el('div', header);
  el('div', title, 'name', n.name);
  el('div', title, 'key', n.id);
  header.title = n.name + ' (' + n.id + ')';
  if (n.id === g.Focus) el('span', header, 'badge', t.BadgeFocus);
  else if (n.Depth != null)
    el('span', header, 'badge', n.Depth === 1 ? t.BadgeDirect : fmt(t.BadgeStepsFormat, n.Depth));
  if (n.Temporary) el('span', header, 'badge', t.BadgeTemp).style.color = '#cdafff';
  if (g.Simulation) {
    const row = el('div', node, 'row numbers');
    if (derived) el('span', row, '', t.Base);
    button(row, '', '−', () => inputValue(n, n.Base - 1));
    const input = el('input', row);
    input.type = 'number';
    input.step = g.Integer ? '1' : 'any';
    input.value = n.Base;
    input.title = t.SimulationBaseTooltip;
    input.setAttribute('aria-label', n.name + ' · ' + t.Base);
    input.onkeydown = (e) => {
      if (e.key === 'Enter') input.blur();
      if (e.key === 'Escape') {
        input.value = n.Base;
        input.blur();
      }
    };
    input.onchange = () => {
      if (!input.reportValidity() || !Number.isFinite(input.valueAsNumber)) {
        input.value = n.Base;
        return;
      }
      inputValue(n, input.valueAsNumber);
    };
    button(row, '', '+', () => inputValue(n, n.Base + 1));
  } else if (!derived) {
    const row = el('div', node, 'row');
    el('span', row, 'truncate', n.category || t.Uncategorized);
    el('span', row, '', fmt(t.BaseValueFormat, n.Base));
  }
  for (const e of n.inputs) {
    const from = nodes.get(e.From),
      field = el('div', node, 'row');
    el('span', field, 'truncate', ids ? from.id : from.name);
    el('b', field, '', e.Value).style.color = from.tint;
    if (!from.Visible) field.title = fmt(t.HiddenContributorTooltipFormat, from.name);
  }
  if (derived && g.Simulation) {
    const row = el('div', node, 'row final');
    el('span', row, '', t.Final);
    el('b', row, '', n.Value);
  }
  const height =
    54 +
    (g.Simulation ? 39 : 0) +
    30 * n.inputs.length +
    (derived ? (g.Simulation ? 39 : 0) : g.Simulation ? 0 : 30);
  const output = vertical ? [width / 2, height] : [width, height / 2];
  if (g.Simulation) {
    const port = button(node, 'port', '+', () => {}, t.OutputPortTooltip);
    at(port, output[0] - 1, output[1] - 1);
  }
  const ports = n.inputs.map((e, i) => {
    const p = vertical
      ? [(width * (i + 1)) / (n.inputs.length + 1), -extra]
      : [0, 68 + (g.Simulation ? 39 : 0) + 30 * i];
    if (nodes.get(e.From).Visible) {
      const dot = el('div', node, 'dot');
      dot.style.background = nodes.get(e.From).tint;
      at(dot, p[0] - 1, p[1] - 1);
    }
    return p;
  });
  return { el: node, width, height, extra, output, ports, x: 0, y: 0 };
}
function arrange() {
  const layers = new Map(),
    depth = new Map(),
    ordered = g.Order.filter((k) => cards.has(k));
  for (const k of ordered)
    depth.set(
      k,
      Math.max(
        0,
        ...nodes
          .get(k)
          .inputs.filter((e) => cards.has(e.From))
          .map((e) => depth.get(e.From) + 1),
      ),
    );
  for (const k of ordered.reverse()) {
    const out = nodes.get(k).outputs.filter((e) => cards.has(e.To));
    if (out.length) depth.set(k, Math.min(...out.map((e) => depth.get(e.To))) - 1);
  }
  for (const [id, card] of cards) {
    const level = depth.get(id);
    if (!layers.has(level)) layers.set(level, []);
    layers.get(level).push([id, card]);
  }
  const cache = positions(),
    gap = vertical ? 76 : 44;
  const height = (c) => c.height + c.extra;
  const breadth = (c) => (vertical ? c.width : height(c)),
    length = (c) => (vertical ? height(c) : c.width);
  let pos = 0;
  for (const level of [...layers.keys()].sort((a, b) => a - b)) {
    const layer = layers.get(level),
      len = Math.max(...layer.map(([, c]) => length(c)));
    let cross = -(layer.reduce((s, [, c]) => s + breadth(c) + gap, 0) - gap) / 2;
    for (const [id, c] of layer) {
      const axis = pos + (len - length(c)) / 2;
      const point = cache.get(id) || { x: vertical ? cross : axis, y: (vertical ? axis : cross) + c.extra };
      Object.assign(c, point);
      at(c.el, c.x, c.y);
      cross += breadth(c) + gap;
    }
    pos += len + (vertical ? 94 : 164);
  }
}
function draw(refit) {
  plane.classList.toggle('vertical', vertical);
  cards.clear();
  $('cards').replaceChildren();
  if (groups) buildGroups();
  else {
    for (const n of nodes.values()) if (n.Visible) cards.set(n.id, makeNode(n));
    arrange();
  }
  connect();
  if (refit || fitted) fit();
  else transform();
}
function buildGroups() {
  const all = categories(),
    keys = [...all.keys()],
    links = new Map();
  if (!all.has(expanded)) expanded = null;
  for (const e of edges) {
    const a = nodes.get(e.From).category,
      b = nodes.get(e.To).category;
    if (a === b) continue;
    const k = JSON.stringify([a, b]);
    if (!links.has(k)) links.set(k, { from: a, to: b, members: [] });
    links.get(k).members.push(e);
  }
  const bundles = [...links.values()];
  const left = (k) => bundles.filter((e) => e.to === k),
    right = (k) => bundles.filter((e) => e.from === k);
  let layers = [];
  if (expanded !== null)
    layers = [left(expanded).map((e) => e.from), [expanded], right(expanded).map((e) => e.to)];
  else {
    const breadth = Math.ceil(Math.sqrt(keys.length * (vertical ? 0.5 : 2)));
    for (let i = 0; i < keys.length; i += breadth) layers.push(keys.slice(i, i + breadth));
  }
  let along = 0;
  const sourceMap = new Map(),
    targetMap = new Map();
  layers.forEach((layer, i) => {
    if (!layer.length) return;
    const height = 58 + (expanded !== null && i === 1 ? 26 * all.get(expanded).length : 0),
      width = 212;
    layer.forEach((key, j) => {
      const active = expanded === key,
        body = el('div', $('cards'), 'group' + (active ? ' active' : ''));
      const toggle = () => showGroups(active ? null : key);
      const heading = button(
        body,
        'group-title truncate',
        (active ? '−   ' : '+   ') + (key || t.Uncategorized),
        toggle,
      );
      let hint = t.StatsButton + ' ' + all.get(key).length + '   ·   ';
      if (expanded !== null && !active) {
        const bundle = bundles.find((e) =>
          i === 0 ? e.from === key && e.to === expanded : e.to === key && e.from === expanded,
        );
        hint += (i === 0 ? t.OutputsButton : t.InputsButton) + ' ' + bundle.members.length;
        heading.title = bundle.members.map(caption).join('\n');
      } else
        hint += t.InputsButton + ' ' + left(key).length + '   ' + t.OutputsButton + ' ' + right(key).length;
      el('div', body, 'group-info', hint).onclick = toggle;
      if (active)
        for (const n of all.get(key)) {
          const row = button(body, 'entry', n.name, () => browse(n.id), n.id);
          if (g.Simulation) el('b', row, '', n.Value);
        }
      const cross =
        (j - (layer.length - 1) / 2) * ((vertical ? width : height) + 24) - (vertical ? width : height) / 2;
      const c = {
        el: body,
        width,
        height,
        extra: 0,
        x: vertical ? cross : along,
        y: vertical ? along : cross,
        key,
        layer: i,
      };
      at(body, c.x, c.y);
      cards.set(JSON.stringify([key, i]), c);
      if (expanded === null || i !== 2) sourceMap.set(key, c);
      if (expanded === null || i !== 0) targetMap.set(key, c);
      body.onpointerenter = () => groupLines(key);
      body.onpointerleave = () => groupLines(null);
    });
    along += (vertical ? height : width) + 84;
  });
  function groupLines(hover) {
    $('edges').replaceChildren();
    for (const e of bundles) {
      if ([expanded, hover].some((k) => k !== null && k !== e.from && k !== e.to)) continue;
      const a = sourceMap.get(e.from),
        b = targetMap.get(e.to),
        dir = Math.sign(b.layer - a.layer);
      const start = vertical
        ? [a.x + a.width / 2, a.y + (dir < 0 ? 0 : a.height)]
        : [a.x + (dir < 0 ? 0 : a.width), a.y + a.height / 2];
      const end = vertical
        ? [b.x + b.width / 2, b.y + (dir > 0 ? 0 : b.height)]
        : [b.x + (dir > 0 ? 0 : b.width), b.y + b.height / 2];
      path(
        elbow(start, end, dir === 0 ? 30 : null),
        hover === null && expanded === null ? '#787878' : '#d5d5d5',
        false,
        null,
        dir > 0 ? 1 : -1,
      );
    }
  }
  groupLines(null);
}
function elbow([x, y], [u, v], offset = null) {
  const m = vertical
    ? offset == null
      ? (y + v) / 2
      : y + offset
    : offset == null
      ? (x + u) / 2
      : x + offset;
  return vertical
    ? [
        [x, y],
        [x, m],
        [u, m],
        [u, v],
      ]
    : [
        [x, y],
        [m, y],
        [m, v],
        [u, v],
      ];
}
function path(points, color, dashed, edge, dir = 1) {
  const d = 'M' + points.map((p) => p.join(',')).join(' L');
  svg('path', $('edges'), {
    d,
    stroke: color,
    'stroke-width': 2,
    'stroke-dasharray': dashed ? '5 5' : 'none',
  });
  const [x, y] = points.at(-1),
    a = vertical ? 0 : dir,
    b = vertical ? dir : 0,
    r = edge ? 5 : 0;
  svg('polygon', $('edges'), {
    points: [
      [x - a * r, y - b * r],
      [x - a * (r + 9) - b * 5, y - b * (r + 9) + a * 5],
      [x - a * (r + 9) + b * 5, y - b * (r + 9) - a * 5],
    ].join(' '),
    stroke: 'none',
    fill: color,
  });
  if (edge && edge.Op >= 0) {
    const hit = svg('path', $('edges'), { d, class: 'pick' });
    hit.onclick = () => edit(edge);
    hit.oncontextmenu = (evt) => edgeMenu(evt, edge);
  }
}
function caption(e) {
  return nodes.get(e.From).name + ' → ' + nodes.get(e.To).name;
}
function connect() {
  const items = [...cards.values()];
  bounds = {
    left: Math.min(...items.map((c) => c.x)) - 26,
    right: Math.max(...items.map((c) => c.x + c.width)) + 32,
    top: Math.min(...items.map((c) => c.y - c.extra)) - 16,
    bottom: Math.max(...items.map((c) => c.y + c.height)) + 32,
  };
  $('chips').replaceChildren();
  if (groups) return;
  $('edges').replaceChildren();
  const placed = [],
    bends = [],
    xy = (x, y) => (vertical ? [y, x] : [x, y]);
  for (const e of edges) {
    const a = cards.get(e.From),
      b = cards.get(e.To);
    if (!a || !b) continue;
    const [x, y] = xy(a.x + a.output[0], a.y + a.output[1]),
      [u, v] = xy(b.x + b.ports[e.row][0], b.y + b.ports[e.row][1]);
    const color = nodes.get(e.From).tint,
      temp = e.Op >= 0 && !e.Original;
    const middle = items
      .filter((c) => c !== a && c !== b)
      .map((c) =>
        vertical
          ? [c.y - c.extra, c.y + c.height, c.x, c.x + c.width]
          : [c.x, c.x + c.width, c.y - c.extra, c.y + c.height],
      )
      .filter(([l, r]) => r > x && l < u);
    const overlaps = ([xx, yy]) => placed.some(([a, b]) => Math.abs(xx - a) < 100 && Math.abs(yy - b) < 29);
    let label, points;
    for (const first of [vertical, !vertical]) {
      const z = vertical ? 13 : 47,
        along = first ? x + z + 20 : u - z - 22,
        p = xy(along, first ? y : v);
      const lo = first ? along + z + 6 : x + 18,
        hi = first ? u - 18 : along - z - 6;
      if (hi < lo || overlaps(p)) continue;
      const mid = (lo + hi) / 2;
      let lane = mid;
      for (const m of [mid, mid - 8, mid + 8, hi, lo])
        if (
          m >= lo &&
          m <= hi &&
          !bends.some(([l, s, t]) => Math.abs(l - m) < 6 && Math.min(y, v) < t && Math.max(y, v) > s)
        ) {
          lane = m;
          break;
        }
      if (
        middle.some(([l, r, s, t]) =>
          r < lane
            ? y > s - 12 && y < t + 12
            : l > lane
              ? v > s - 12 && v < t + 12
              : Math.min(y, v) < t + 12 && Math.max(y, v) > s - 12,
        )
      )
        continue;
      label = p;
      points = [xy(x, y), xy(lane, y), xy(lane, v), xy(u, v)];
      bends.push([lane, Math.min(y, v), Math.max(y, v)]);
      break;
    }
    if (!label) {
      const center = (y + v) / 2;
      for (let i = 0; ; i++) {
        const lane = center + (i % 2 ? -1 : 1) * Math.ceil(i / 2) * (vertical ? 103 : 32),
          p = xy((x + u) / 2, lane);
        if (
          overlaps(p) ||
          items.some((c) => {
            const [l, r, s, t] = vertical
              ? [c.y - c.extra, c.y + c.height, c.x, c.x + c.width]
              : [c.x, c.x + c.width, c.y - c.extra, c.y + c.height];
            return (
              l < Math.max(x, u) + 6 &&
              r > Math.min(x, u) - 6 &&
              lane > s - (vertical ? 53 : 21) &&
              lane < t + (vertical ? 53 : 21)
            );
          })
        )
          continue;
        label = p;
        points = [xy(x, y), xy(x + 22, y), xy(x + 22, lane), xy(u - 22, lane), xy(u - 22, v), xy(u, v)];
        break;
      }
    }
    placed.push(label);
    path(points, color, temp, e);
    const chip =
      e.Op < 0 ? el('span', $('chips'), 'chip', e.Label) : button($('chips'), 'chip', e.Label, () => edit(e));
    if (e.Op >= 0) chip.oncontextmenu = (evt) => edgeMenu(evt, e);
    chip.style.setProperty('--edge', color);
    chip.style.color = color;
    at(chip, ...label);
    chip.title =
      caption(e) +
      '\n' +
      (e.Op < 0
        ? e.Label
        : labels.Ops[e.Op] +
          ' · ' +
          e.Label +
          '\n' +
          (temp ? t.WireEditDeleteTooltip : t.WireEditSimulationTooltip));
    bounds.left = Math.min(bounds.left, label[0] - 50);
    bounds.right = Math.max(bounds.right, label[0] + 50);
    bounds.top = Math.min(bounds.top, label[1] - 16);
    bounds.bottom = Math.max(bounds.bottom, label[1] + 16);
  }
}
function transform() {
  plane.style.transform = 'translate(' + panX + 'px,' + panY + 'px) scale(' + scale + ')';
  plane.style.setProperty('--stroke', 2 / scale + 'px');
  box.style.backgroundPosition = panX + 'px ' + panY + 'px';
  box.style.backgroundSize = Math.max(16, 28 * scale) + 'px ' + Math.max(16, 28 * scale) + 'px';
  $('zoom').textContent = Math.round(scale * 100) + '%';
}
function fit() {
  if (!bounds || !box.clientWidth) return;
  fitted = true;
  scale = clamp(
    Math.min(
      (box.clientWidth - 16) / (bounds.right - bounds.left),
      (box.clientHeight - 16) / (bounds.bottom - bounds.top),
    ),
    0.1,
    1,
  );
  panX = (box.clientWidth - scale * (bounds.left + bounds.right)) / 2;
  panY = (box.clientHeight - scale * (bounds.top + bounds.bottom)) / 2;
  transform();
}
function zoom(v, x = box.clientWidth / 2, y = box.clientHeight / 2) {
  fitted = false;
  const next = clamp(v, 0.1, 2);
  panX = x - ((x - panX) * next) / scale;
  panY = y - ((y - panY) * next) / scale;
  scale = next;
  transform();
}
function coords(e) {
  const b = box.getBoundingClientRect();
  return [(e.clientX - b.left - panX) / scale, (e.clientY - b.top - panY) / scale];
}
box.onwheel = (e) => {
  e.preventDefault();
  const b = box.getBoundingClientRect();
  zoom(scale * Math.exp(-e.deltaY * 0.0016), e.clientX - b.left, e.clientY - b.top);
};
box.onpointerdown = (e) => {
  if (e.button !== 0 || e.target.closest('.chip,input,.pick,.group,button:not(.port)')) return;
  const node = e.target.closest('.node'),
    id = node?.dataset.key,
    card = cards.get(id);
  if (id) select(id);
  drag = { card, id, x: e.clientX, y: e.clientY, left: card ? card.x : panX, top: card ? card.y : panY };
  if (e.target.closest('.port'))
    drag.path = svg('path', $('edges'), { stroke: nodes.get(id).tint, 'stroke-width': 2 });
  box.setPointerCapture(e.pointerId);
  box.classList.add('dragging');
};
box.onpointermove = (e) => {
  if (!drag) return;
  const { card, id, path } = drag,
    dx = e.clientX - drag.x,
    dy = e.clientY - drag.y;
  if (path) {
    path.style.pointerEvents = 'none';
    const a = [card.x + card.output[0], card.y + card.output[1]],
      b = coords(e);
    path.setAttribute(
      'd',
      'M' +
        elbow(a, b)
          .map((p) => p.join(','))
          .join(' L'),
    );
    for (const [k, n] of cards)
      n.el.classList.toggle(
        'dest',
        k !== id && n.el.contains(document.elementFromPoint(e.clientX, e.clientY)),
      );
  } else if (card) {
    fitted = false;
    card.x = drag.left + dx / scale;
    card.y = drag.top + dy / scale;
    at(card.el, card.x, card.y);
    positions().set(id, { x: card.x, y: card.y });
    connect();
  } else {
    fitted = false;
    panX = drag.left + dx;
    panY = drag.top + dy;
    transform();
  }
};
function endDrag(e) {
  if (!drag) return;
  const { path, id } = drag;
  drag = null;
  box.classList.remove('dragging');
  if (path) {
    path.remove();
    for (const n of cards.values()) n.el.classList.remove('dest');
    const target =
      e?.type === 'pointerup'
        ? document.elementFromPoint(e.clientX, e.clientY)?.closest('.node')?.dataset.key
        : null;
    if (target && target !== id)
      edit({ index: -1, From: id, To: target, EditOp: 0, EditAmount: 1, EditPer: 1 });
  }
}
box.onpointerup = box.onpointercancel = box.onlostpointercapture = endDrag;

function dialog(title, apply, save, remove) {
  const fields = $('fields');
  fields.oninput = null;
  fields.replaceChildren();
  $('error').textContent = '';
  q('#modal h2').textContent = title;
  $('cancel').hidden = !save;
  $('cancel').textContent = t.CancelButton;
  $('apply').textContent = apply;
  $('delete').hidden = !remove;
  $('delete').textContent = t.DeleteButton;
  $('delete').onclick = () => {
    modal.close();
    remove?.();
  };
  $('form').onsubmit = (event) => {
    event.preventDefault();
    try {
      const error = save?.();
      if (error) {
        $('error').textContent = error;
        return;
      }
      modal.close();
    } catch (error) {
      $('error').textContent = error.message;
    }
  };
  modal.showModal();
  return fields;
}
function confirmAction(title, message, action) {
  const fields = dialog(title, t.OkButton, () => {
    action();
  });
  fields.textContent = message;
}
$('cancel').onclick = () => modal.close();
function edit(e) {
  const from = nodes.get(e.From),
    to = nodes.get(e.To);
  const fields = dialog(
    caption(e),
    e.index < 0 ? t.LinkInSimulationButton : t.ApplyInSimulationButton,
    () => {
      const error = api.Edit(e.index, e.From, e.To, per.valueAsNumber, amount.valueAsNumber, +op.value);
      if (error) return error;
      if (!analysis) selection = e.To;
      render(e.index < 0);
    },
    e.index >= 0 && !e.Original
      ? () => {
          api.DeleteLink(e.index);
          render(true);
        }
      : null,
  );
  if (e.Original) {
    const row = el('div', fields, 'row');
    el('span', row, '', t.OriginalRuleLabel + '    ' + e.Original);
    button(
      row,
      '',
      t.UseOriginalButton,
      () => {
        per.value = e.OriginalPer;
        amount.value = e.OriginalAmount;
        op.value = e.OriginalOp;
        update();
      },
      t.UseOriginalTooltip,
    );
  }
  const per = field(fields, t.FieldPer, e.EditPer),
    amount = field(fields, labels.AmountLabels[e.EditOp], e.EditAmount);
  if (g.Integer) per.min = 1;
  const op = field(fields, t.FieldOperation, '', 'select');
  labels.Ops.forEach((name, i) => op.add(new Option(name, i)));
  op.value = e.EditOp;
  const tip = el('p', fields),
    demo = el('div', fields, 'example');
  el('b', demo, '', t.ExampleHeader.replace(/<\/?b>/g, ''));
  const line = el('div', demo, 'row');
  const sample = field(line, from.name, from.Value),
    base = field(line, fmt(t.ExampleTargetBaseFormat, to.name), to.Base),
    out = el('output', demo);
  function update() {
    amount.labels[0].querySelector('span').textContent = labels.AmountLabels[+op.value];
    amount.step = g.Integer && +op.value !== 2 ? '1' : 'any';
    tip.textContent = labels.Tips[+op.value];
    $('error').textContent = '';
    out.textContent = api.Example(
      e.From,
      e.To,
      per.valueAsNumber,
      amount.valueAsNumber,
      +op.value,
      sample.valueAsNumber,
      base.valueAsNumber,
    );
  }
  fields.oninput = update;
  update();
  amount.focus();
  amount.select();
}
function addDialog(title, add) {
  const fields = dialog(title, g.Simulation ? t.AddButton : t.AddInSimulationButton, add);
  if (!g.Simulation) el('div', fields, 'switch-notice', t.SwitchForAddNotice);
  return fields;
}
function placed(id, point) {
  // Use the simulation layout even when this action started in View.
  if (!g.Simulation) snapshot();
  positions().set(id, { x: point[0], y: point[1] });
  selection = id;
  $('search').value = '';
  render();
}
function newStat(point) {
  const fields = addDialog(t.AddTempStatTitle, () => {
    const id = key.value.trim(),
      error = api.AddStat(id, name.value.trim(), cat.value, base.valueAsNumber);
    if (error) return error;
    placed(id, point);
  });
  fields.oninput = null;
  const name = field(fields, t.FieldName, '', 'text'),
    key = field(fields, t.FieldId, '', 'text'),
    cat = field(fields, t.FieldCategory, '', 'select'),
    base = field(fields, t.FieldBaseValue, 0);
  name.maxLength = 30;
  key.maxLength = 64;
  for (const k of categories().keys()) cat.add(new Option(k || t.Uncategorized, k));
  cat.required = false;
  name.focus();
}
function popup(e, choices) {
  e.preventDefault();
  e.stopPropagation();
  menu.replaceChildren();
  for (const [text, fn] of choices) {
    const item = button(menu, '', text, () => {
      menu.hidden = true;
      fn();
    });
    item.disabled = !fn;
  }
  menu.hidden = false;
  at(
    menu,
    Math.min(e.clientX, innerWidth - menu.offsetWidth - 6),
    Math.min(e.clientY, innerHeight - menu.offsetHeight - 6),
  );
}
document.addEventListener('pointerdown', (e) => {
  if (!menu.contains(e.target)) menu.hidden = true;
});
function edgeMenu(evt, e) {
  const choices = [[t.MenuEditLink, () => edit(e)]];
  if (!e.Original)
    choices.push([
      t.MenuDeleteLink,
      () => {
        api.DeleteLink(e.index);
        render(true);
      },
    ]);
  popup(evt, choices);
}
box.oncontextmenu = (e) => {
  if (groups || e.target.closest('input')) return;
  const key = e.target.closest('.node')?.dataset.key;
  if (key) {
    if (g.Simulation && nodes.get(key).Temporary)
      popup(e, [
        [
          t.MenuDeleteTempStat,
          () =>
            confirmAction(
              t.DeleteTempStatTitle,
              fmt(t.DeleteTempStatMessageFormat, nodes.get(key).name),
              () => {
                api.DeleteStat(key);
                positions().delete(key);
                render(true);
              },
            ),
        ],
      ]);
    return;
  }
  const point = coords(e);
  const choices = [[t.MenuNewTempStat, () => newStat(point)]];
  if (g.Nodes.some((n) => !n.Visible))
    choices.push([
      t.MenuAddNode,
      () => {
        const fields = addDialog(t.MenuAddNode, () => {
          const id = list.value;
          api.Place(id);
          placed(id, point);
        });
        const list = el('select', fields);
        list.style.width = '100%';
        for (const n of nodes.values())
          if (!n.Visible) list.add(new Option(n.name + ' (' + n.id + ')', n.id));
      },
    ]);
  else choices.push([t.MenuAddNode, null]);
  popup(e, choices);
};
function load(i) {
  source = i;
  api.Load(source);
  selection = '';
  scope = 0;
  groups = false;
  expanded = null;
  analysis = false;
  pair = 0;
  gain = false;
  $('compare').checked = true;
  folded.clear();
  layouts.clear();
  $('search').value = '';
  $('source').value = source;
  render(true);
}
$('source').onchange = (e) => {
  const i = +e.target.value;
  if (!g.Edited) {
    load(i);
    return;
  }
  e.target.value = source;
  confirmAction(t.SwitchSourceTitle, t.SwitchSourceMessage, () => load(i));
};
$('language').onchange = (e) => {
  lang = +e.target.value;
  try {
    localStorage.setItem('lumera.lang', locales[lang]);
  } catch {
    /* Keep this page usable in private browsing. */
  }
  url.searchParams.set('lang', locales[lang]);
  window.history.replaceState(null, '', url);
  translate();
  render();
};
$('overview').onclick = () => browse();
$('groups').onclick = () => (groups && expanded === null ? browse() : showGroups());
$('search').oninput = sidebar;
$('list').onclick = () => {
  q('aside').hidden = !q('aside').hidden;
  active('list', !q('aside').hidden);
  fit();
};
$('incoming').onclick = () => browse(selection, g.Incoming ? 1 : 2);
$('outgoing').onclick = () => browse(selection, g.Outgoing ? 1 : 3);
for (const id of ['original', 'simulation'])
  $(id).onclick = () => {
    const simulation = id === 'simulation';
    if (simulation === g.Simulation) return;
    api.Mode(simulation);
    render(true);
  };
$('reset').onclick = () =>
  confirmAction(t.ResetTitle, t.ResetMessage, () => {
    api.Reset();
    selection = '';
    scope = 0;
    layouts.clear();
    pair = 0;
    gain = false;
    $('low').value = '';
    $('compare').checked = true;
    render(true);
  });
$('reload').onclick = () => confirmAction(t.ReloadTitle, t.ReloadMessage, () => load(source));
$('ids').onclick = () => {
  ids = !ids;
  render();
};
$('order').onclick = () => {
  const fields = dialog(t.EvaluationOrderTitle, t.CloseButton);
  const list = el('ol', fields);
  for (const id of g.Order) el('li', list, '', nodes.get(id).name + '  (' + id + ')');
};
$('direction').onclick = () => {
  vertical = !vertical;
  render(true);
};
$('arrange').onclick = () => {
  positions().clear();
  draw(true);
};
$('fit').onclick = fit;
$('zoom').onclick = () => zoom(1);
$('plus').onclick = () => zoom(scale * 1.2);
$('minus').onclick = () => zoom(scale / 1.2);
function toggleView(show) {
  if (analysis === show) return;
  analysis = show;
  if (show) {
    pair = Math.max(
      0,
      edges.findIndex((e) => e.From === selection || e.To === selection),
    );
    $('low').value = '';
  }
  render();
}
$('analysis').onclick = () => toggleView(true);
$('nodes').onclick = () => toggleView(false);
document.addEventListener('keydown', (e) => {
  if (e.key === 'Escape') {
    menu.hidden = true;
    endDrag();
    return;
  }
  if (e.target.closest('input,select') || modal.open || e.ctrlKey || e.altKey || e.metaKey || e.repeat)
    return;
  if (e.key.toLowerCase() === 'g') toggleView(!analysis);
  if (e.key.toLowerCase() === 'f' && !analysis) fit();
});
function chart() {
  $('empty').hidden = !!edges.length;
  $('series').hidden = !edges.length;
  $('status').textContent = edges.length ? t.AnalysisHint : t.NoLinks;
  if (!edges.length) return;
  pair = clamp(pair, 0, edges.length - 1);
  $('pair').replaceChildren(...edges.map((e) => new Option(caption(e) + '    ' + e.Label, e.index)));
  $('pair').value = pair;
  const edge = edges[pair],
    n = nodes.get(edge.From);
  $('params').hidden = !g.Simulation || edge.Op < 0;
  $('rule').disabled = edge.Op < 0;
  $('rule').textContent = edge.Label;
  $('per').value = edge.Per;
  $('per').step = g.Integer ? '1' : 'any';
  $('amount').step = g.Integer && edge.Op !== 2 ? '1' : 'any';
  $('amount').value = edge.EditAmount;
  $('amount-title').textContent = labels.AmountLabels[edge.Op] ?? '';
  if (!$('low').value) {
    const start = n.Base >= 0 && n.Base <= 50 ? 0 : clamp(Math.trunc(n.Base) - 25, -2147483648, 2147483597);
    $('low').value = start;
    $('high').value = start + 50;
    $('cursor').dataset.point = n.Base;
  }
  $('comparison').hidden = !g.Simulation || n.Temporary || nodes.get(edge.To).Temporary;
  const compare = !$('comparison').hidden && $('compare').checked;
  $('baseline').hidden = $('before').hidden = $('difference').hidden = !compare;
  $('baseline').textContent = '– –  ' + t.OriginalButton + '   ' + (edge.Original || '');
  $('current').textContent =
    '━━  ' + (g.Simulation ? t.SimulationButton : t.OriginalButton) + '   ' + edge.Label;
  active('gain', gain);
  active('curve', !gain);
  rangeStart = int($('low').value);
  rangeEnd = int($('high').value);
  const sample = (original) => {
    const values = Array.from(
      api.Sample(edge.From, edge.To, rangeStart, rangeEnd - rangeStart + 1, original),
    );
    return gain ? values.slice(1).map((x, i) => x - values[i]) : values;
  };
  series = sample(false);
  baseline = compare ? sample(true) : null;
  $('cursor').min = rangeStart + Number(gain);
  $('cursor').max = rangeEnd;
  $('cursor').value = $('cursor').dataset.point;
  drawPlot();
}
let axis;
function drawPlot() {
  if (!analysis || !series || !edges.length) return;
  const plot = $('plot'),
    w = plot.clientWidth,
    h = plot.clientHeight;
  if (w < 90 || h < 80) return;
  plot.replaceChildren();
  const vals = series.concat(baseline || []),
    min = Math.min(...vals, 0),
    max = Math.max(...vals, min + 1);
  const left = Math.max(48, Math.max(String(min).length, String(max).length) * 7 + 16),
    width = w - left - 25,
    height = h - 53;
  const steps = Math.max(1, series.length - 1),
    x = (i) => left + (i / steps) * width,
    y = (v) => 20 + ((max - v) / (max - min)) * height;
  axis = { x, left, width, steps };
  const line = (p, color = '#454545') => svg('path', plot, { d: p, stroke: color, 'stroke-width': 1 });
  const label = (xx, yy, text, align = 'middle') => {
    svg('text', plot, { x: xx, y: yy, 'text-anchor': align }).textContent = text;
  };
  const divisions = Math.min(6, Math.max(1, Math.floor(height / 40)));
  for (let i = 0; i <= divisions; i++) {
    const v = Number((min + (i * (max - min)) / divisions).toPrecision(6));
    line('M' + left + ' ' + y(v) + 'h' + width);
    label(left - 10, y(v) + 4, v, 'end');
  }
  const ticks = Math.min(steps, Math.max(1, Math.min(10, Math.floor(width / 76))));
  for (let i = 0; i <= ticks; i++) {
    const k = Math.round((i * steps) / ticks);
    line('M' + x(k) + ' 20v' + height);
    label(x(k), h - 12, Number($('cursor').min) + k);
  }
  function curve(values, color, dash) {
    let d = 'M' + x(0) + ' ' + y(values[0]);
    for (let i = 1; i < values.length; i++) d += 'H' + x(i) + 'V' + y(values[i]);
    if (values.length === 1) d += 'h' + width;
    svg('path', plot, { d, stroke: color, 'stroke-width': 2, 'stroke-dasharray': dash });
  }
  curve(series, g.Simulation ? '#81e4bf' : '#ddd', 'none');
  if (baseline) curve(baseline, '#d0d0d0', '6 5');
  const value = +$('cursor').value,
    index = value - Number($('cursor').min),
    v = series[index];
  line('M' + x(index) + ' 12V' + (h - 28), '#ddd');
  svg('circle', plot, { cx: x(index), cy: y(v), r: 5, fill: '#81e4bf', stroke: '#222' });
  $('point').textContent = nodes.get(edges[pair].From).name + '  ' + (gain ? value - 1 + ' → ' : '') + value;
  const signed = (n) => (n > 0 ? '+' : '') + n;
  $('after').textContent =
    (g.Simulation ? t.SimulationButton : t.OriginalButton) + '  ' + (gain ? signed(v) : v);
  if (baseline) {
    $('before').textContent = t.OriginalButton + '  ' + baseline[index];
    $('difference').textContent = t.Difference + '  ' + signed(v - baseline[index]);
  }
}
$('cursor').oninput = () => {
  const v = +$('cursor').value;
  $('cursor').dataset.point = v;
  if (g.Simulation) {
    api.SetInput(edges[pair].From, v);
    g.Edited = true;
  }
  drawPlot();
};
function moveCursor(e) {
  if (!axis) return;
  const k = clamp((e.clientX - $('plot').getBoundingClientRect().left - axis.left) / axis.width, 0, 1);
  $('cursor').value = Number($('cursor').min) + Math.round(k * axis.steps);
  $('cursor').oninput();
}
$('plot').onpointerdown = (e) => {
  $('plot').setPointerCapture(e.pointerId);
  moveCursor(e);
};
$('plot').onpointermove = (e) => {
  if ($('plot').hasPointerCapture(e.pointerId)) moveCursor(e);
};
$('pair').onchange = () => {
  pair = +$('pair').value;
  $('low').value = '';
  render();
};
$('rule').onclick = () => edit(edges[pair]);
$('compare').onchange = chart;
$('curve').onclick = () => {
  gain = false;
  chart();
};
$('gain').onclick = () => {
  gain = true;
  chart();
};
$('per').onchange = $('amount').onchange = () => {
  const e = edges[pair],
    error = api.Edit(pair, e.From, e.To, $('per').valueAsNumber, $('amount').valueAsNumber, e.Op);
  render();
  if (error) $('status').textContent = error;
};
$('low').onchange = $('high').onchange = () => {
  const lo = int($('low').value),
    hi = int($('high').value);
  if (hi <= lo || hi - lo > 512) {
    $('low').value = rangeStart;
    $('high').value = rangeEnd;
    $('status').textContent = fmt(t.RangeHint, 512);
    return;
  }
  $('low').value = lo;
  $('high').value = hi;
  chart();
};
new ResizeObserver(() => {
  if (analysis) drawPlot();
  else if (fitted) fit();
}).observe(document.body);
translate();
api.Mode(true);
render(true);
$('loading').remove();
