'use strict';
const test = require('node:test');
const assert = require('node:assert');
const Ids = require('../../docs/javascripts/ids.js');

// A page reduced to what the script touches: a box holding the table's rows.
function page(rows) {
  const make = (tag) => ({ tag, className: '', attrs: {}, children: [], textContent: '', value: '', hidden: false, listeners: {},
    setAttribute(k, v) { this.attrs[k] = v; }, getAttribute(k) { return this.attrs[k]; },
    appendChild(c) { this.children.push(c); return c; },
    insertBefore(c, before) { this.children.splice(Math.max(0, this.children.indexOf(before)), 0, c); return c; },
    addEventListener(name, f) { this.listeners[name] = f; } });
  const box = make('div');
  const table = box.appendChild(make('table'));
  const trs = rows.map(([kind, id, name, detail]) => {
    const tr = make('tr');
    tr.setAttribute('data-kind', kind);
    tr.textContent = [kind, id, name, detail].join('\n');
    return tr;
  });
  box.querySelectorAll = (selector) => (selector === 'tr[data-kind]' ? trs : []);
  const doc = { createElement: make, querySelectorAll: (selector) => (selector === '.pl-ids' ? [box] : []) };
  return { doc, box, table, trs };
}

const all = (e, tag) => (e.tag === tag ? [e] : []).concat((e.children || []).flatMap((c) => all(c, tag)));

test('a row matches when every word is in its text, and its kind is the one picked', () => {
  const row = { kind: 'fighter', text: 'fighter\nproton_unit_id\nProton\nElement, tier 1' };
  for (const query of ['', '  ', 'proton', 'PROTON element', 'proton_unit', 'tier 1']) {
    assert.ok(Ids.matches(row, query, ''), query);
  }
  assert.ok(Ids.matches(row, 'proton', 'fighter'));
  assert.ok(!Ids.matches(row, 'proton', 'emote'));
  assert.ok(!Ids.matches(row, 'proton atom', ''));
});

test('the kind list holds each kind once, in the order the table first shows it', () => {
  assert.deepStrictEqual(Ids.kinds([{ kind: 'fighter' }, { kind: 'legion' }, { kind: 'fighter' }, { kind: 'emote' }]),
    ['fighter', 'legion', 'emote']);
});

test('the count says how many ids show', () => {
  assert.strictEqual(Ids.counted(3, 3), '3 ids');
  assert.strictEqual(Ids.counted(1, 3), '1 of 3 ids');
  assert.strictEqual(Ids.counted(1, 1), '1 id');
});

test('the search and the kind list above the table hide the rows that do not match', () => {
  const { doc, box, table, trs } = page([
    ['fighter', 'proton_unit_id', 'Proton', 'Element, tier 1'],
    ['fighter', 'atom_unit_id', 'Atom', 'Element, tier 1'],
    ['playstyle', 'greed_mastermind_id', 'Greed', 'number 2'],
  ]);
  Ids.attach(doc);
  assert.strictEqual(box.children[box.children.length - 1], table, 'the filter sits above the table');
  const [search] = all(box, 'input');
  const [kind] = all(box, 'select');
  const [count] = all(box, 'span');
  const none = all(box, 'p').find((p) => p.className === 'pl-ids-none');
  const shown = () => trs.filter((tr) => !tr.hidden).map((tr) => tr.textContent.split('\n')[1]);
  assert.deepStrictEqual(all(kind, 'option').map((o) => [o.attrs.value, o.textContent]),
    [['', 'All kinds'], ['fighter', 'fighter'], ['playstyle', 'playstyle']]);
  assert.strictEqual(count.textContent, '3 ids');
  assert.ok(none.hidden);

  search.value = 'element';
  search.listeners.input();
  assert.deepStrictEqual(shown(), ['proton_unit_id', 'atom_unit_id']);
  assert.strictEqual(count.textContent, '2 of 3 ids');

  search.value = '';
  kind.value = 'playstyle';
  kind.listeners.change();
  assert.deepStrictEqual(shown(), ['greed_mastermind_id']);

  search.value = 'proton';
  search.listeners.input();
  assert.deepStrictEqual(shown(), []);
  assert.ok(!none.hidden);
  assert.strictEqual(count.textContent, '0 of 3 ids');
});
