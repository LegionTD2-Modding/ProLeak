'use strict';
const test = require('node:test');
const assert = require('node:assert');
const List = require('../../docs/javascripts/plugins.js');

const AUTHORITY = 'https://raw.githubusercontent.com/LegionTD2-Modding/.github/main/authority/authority.json';
const REGISTRY = 'https://raw.githubusercontent.com/LegionTD2-Modding/ProLeakApprovedPlugins/main/approved.json';
const HELMET = '../images/emblem.svg';

const A = 'a'.repeat(40);
const B = 'b'.repeat(40);
const v = (version, commit, notes) => ({ version, commit, notes: notes === undefined ? 'Notes.' : notes });
// A registry plugin with one approved version unless it names its own.
const plugin = (p) => Object.assign({ versions: [v('1.0.0', A)] }, p);
const registry = (plugins) => JSON.stringify({ schema: 2, plugins: plugins.map(plugin) });

test('the authority file names the registry, over https only', () => {
  assert.strictEqual(List.registryUrl(JSON.stringify({ schema: 1, registry: REGISTRY })), REGISTRY);
  assert.throws(() => List.registryUrl(JSON.stringify({ schema: 1, registry: 'http://example.com/p.json' })), /must be https/);
  assert.throws(() => List.registryUrl(JSON.stringify({ schema: 2, registry: REGISTRY })), /unknown schema '2'/);
  assert.throws(() => List.registryUrl('nope'), /not valid JSON/);
});

test('the registry is read as ProLeak reads it, and refused whole on the same faults', () => {
  const ok = { id: 'kidev.unit-tags', repo: 'kidev/ltd2-unit-tags', description: 'Names above fighters.' };
  assert.deepStrictEqual(List.entries(registry([Object.assign({ versions: [v('0.1.0', A), v('0.2.0', B)] }, ok)])),
    [Object.assign({ version: '0.2.0', commit: B }, ok)]);
  assert.throws(() => List.entries(JSON.stringify({ schema: 1, plugins: [] })), /unknown schema '1'/);
  assert.throws(() => List.entries(registry([Object.assign({}, ok, { versions: [] })])), /no versions/);
  assert.throws(() => List.entries(registry([Object.assign({}, ok, { versions: [v('1.0.0', 'abc1234')] })])), /bad commit/);
  assert.throws(() => List.entries(registry([Object.assign({}, ok, { versions: [v('1.0.0', A.toUpperCase())] })])), /bad commit/);
  assert.deepStrictEqual(List.entries(registry([])), []);
  assert.throws(() => List.entries(registry([{ id: 'Bad Id', repo: 'a/b' }])), /bad id/);
  assert.throws(() => List.entries(registry([{ id: 'a.b', repo: 'a/..' }])), /bad repo/);
  assert.throws(() => List.entries(registry([{ id: 'a.b', repo: 'javascript:alert(1)' }])), /bad repo/);
  assert.throws(() => List.entries(registry([ok, Object.assign({}, ok, { repo: 'x/y' })])), /listed twice/);
  assert.throws(() => List.entries(registry([ok, Object.assign({}, ok, { id: 'other.id', repo: 'KIDEV/ltd2-unit-tags' })])), /listed twice/);
  assert.throws(() => List.entries(JSON.stringify({ schema: 2 })), /no plugins list/);
});

test('a plugin.yml gives its top-level name, author and description, quoted or not', () => {
  const m = List.manifest('id: a.b\nname: "Unit tags"\nauthor: kidev # me\ndescription: \'Says: hi\'\nsettings:\n  name: nested\n');
  assert.deepStrictEqual([m.name, m.author, m.description], ['Unit tags', 'kidev', 'Says: hi']);
});

test('a card falls back to the id, the owner and the helmet, and links only to the repository on GitHub', () => {
  const entry = { id: 'a.b', repo: 'owner/repo', description: '' };
  assert.deepStrictEqual(List.card(entry, null, HELMET), { id: 'a.b', name: 'a.b', author: 'owner', description: '', source: 'https://github.com/owner/repo',
    repo: 'owner/repo', icon: HELMET });
  const named = List.card(Object.assign({}, entry, { description: 'From the registry.' }), { name: 'AB', author: 'Someone', description: 'From the manifest.' });
  assert.deepStrictEqual([named.name, named.author, named.description], ['AB', 'Someone', 'From the registry.']);
});

// A page reduced to what the script touches.
function page() {
  const make = (tag) => ({ tag, className: '', attrs: {}, children: [], textContent: '', value: '', hidden: false, listeners: {},
    setAttribute(k, v) { this.attrs[k] = v; }, getAttribute(k) { return this.attrs[k]; },
    appendChild(c) { this.children.push(c); return c; },
    addEventListener(name, f) { this.listeners[name] = f; } });
  const box = make('div');
  box.setAttribute('data-authority', AUTHORITY);
  box.setAttribute('data-helmet', HELMET);
  Object.defineProperty(box, 'textContent', { get() { return ''; }, set() { box.children = []; } });
  const doc = { createElement: make, createTextNode: (t) => ({ tag: '#text', textContent: t }), querySelectorAll: () => [box] };
  return { doc, box };
}

const text = (e) => (e.tag === '#text' ? e.textContent : (e.textContent || '') + e.children.map(text).join(''));
const all = (e, tag) => (e.tag === tag ? [e] : []).concat((e.children || []).flatMap((c) => all(c, tag)));

function fetcher(files) {
  return (url) => Promise.resolve(url in files
    ? { ok: true, status: 200, text: () => Promise.resolve(files[url]) }
    : { ok: false, status: 404, text: () => Promise.resolve('') });
}

test('the list follows the authority to the registry and each plugin.yml, with text only as text', async () => {
  const { doc, box } = page();
  await List.load(doc, fetcher({
    [AUTHORITY]: JSON.stringify({ schema: 1, registry: REGISTRY }),
    [REGISTRY]: registry([{ id: 'a.b', repo: 'me/ab', description: '<img src=x onerror=alert(1)>' }, { id: 'c.d', repo: 'you/cd' }]),
    ['https://raw.githubusercontent.com/me/ab/' + A + '/plugin.yml']: 'name: AB\nauthor: Me\n',
  }));
  const cards = all(box, 'li');
  assert.strictEqual(cards.length, 2);
  assert.match(text(cards[0]), /^AB by Mea\.b<img src=x onerror=alert\(1\)>Source: me\/ab$/);
  // The second plugin.yml is missing: its card keeps to the registry.
  assert.match(text(cards[1]), /^c\.d by youc\.dSource: you\/cd$/);
  assert.deepStrictEqual(all(box, 'a').map((a) => a.attrs.href), ['https://github.com/me/ab', 'https://github.com/you/cd']);
  assert.deepStrictEqual(all(box, 'img').map((i) => i.attrs.src), [HELMET, HELMET]);
});

test('an empty registry says so, and one that cannot be read says why', async () => {
  let { doc, box } = page();
  await List.load(doc, fetcher({ [AUTHORITY]: JSON.stringify({ schema: 1, registry: REGISTRY }), [REGISTRY]: registry([]) }));
  assert.strictEqual(text(box), 'The registry lists no plugins yet.');
  ({ doc, box } = page());
  await List.load(doc, fetcher({ [AUTHORITY]: JSON.stringify({ schema: 1, registry: REGISTRY }) }));
  assert.strictEqual(text(box), 'The plugin list could not be read (' + REGISTRY + ' answered 404).');
});

test('a plugin.yml icon inside the repository is the card picture; any other falls back to the helmet', () => {
  const entry = { id: 'a.b', repo: 'owner/repo', description: '', version: '1.0.0', commit: A };
  assert.strictEqual(List.card(entry, { icon: 'art/icon.png' }, HELMET).icon, 'https://raw.githubusercontent.com/owner/repo/' + A + '/art/icon.png');
  for (const icon of ['../x.png', 'https://evil.example/x.png', 'icon.svg', '/abs.png']) {
    assert.strictEqual(List.card(entry, { icon }, HELMET).icon, HELMET, icon);
  }
});

test('the card reads plugin.yml and the icon at the approved commit', async () => {
  const { doc, box } = page();
  const asked = [];
  const files = {
    [AUTHORITY]: JSON.stringify({ schema: 1, registry: REGISTRY }),
    [REGISTRY]: registry([{ id: 'a.b', repo: 'me/ab', versions: [v('1.0.0', A), v('1.1.0', B)] }]),
    ['https://raw.githubusercontent.com/me/ab/' + B + '/plugin.yml']: 'name: AB\nicon: icon.png\n',
  };
  await List.load(doc, (url, opts) => { asked.push(url); return fetcher(files)(url, opts); });
  assert.ok(asked.includes('https://raw.githubusercontent.com/me/ab/' + B + '/plugin.yml'));
  assert.deepStrictEqual(all(box, 'img').map((i) => i.attrs.src), ['https://raw.githubusercontent.com/me/ab/' + B + '/icon.png']);
});

test('a card matches when every word is in its name, id or description, and its author is the one picked', () => {
  const c = { id: 'kidev.unit-tags', name: 'Unit tags', author: 'kidev', description: 'Names above fighters.' };
  for (const query of ['', '  ', 'unit', 'TAGS unit', 'kidev.unit', 'above fight']) {
    assert.ok(List.matches(c, query, ''), query);
  }
  assert.ok(List.matches(c, 'tags', 'kidev'));
  assert.ok(!List.matches(c, 'tags', 'someone'));
  assert.ok(!List.matches(c, 'unit pov', ''));
  assert.ok(!List.matches(Object.assign({}, c, { author: 'Someone' }), 'someone', ''), 'the author is matched by the list, not the search');
});

test('the author list holds each author once, in alphabetical order', () => {
  assert.deepStrictEqual(List.authors([{ author: 'zed' }, { author: 'Amy' }, { author: 'bob' }, { author: 'zed' }]), ['Amy', 'bob', 'zed']);
});

test('the list is in alphabetical order, and the search and the author list hide the cards that do not match', async () => {
  const { doc, box } = page();
  await List.load(doc, fetcher({
    [AUTHORITY]: JSON.stringify({ schema: 1, registry: REGISTRY }),
    [REGISTRY]: registry([{ id: 'c.zoom', repo: 'you/zoom', description: 'Zooms the camera.' },
      { id: 'a.tags', repo: 'me/tags', description: 'Names above fighters.' }, { id: 'b.pov', repo: 'me/pov' }]),
  }));
  const [search] = all(box, 'input');
  const [author] = all(box, 'select');
  const [count] = all(box, 'span');
  const none = all(box, 'p').find((p) => p.className === 'pl-plugin-none');
  const shown = () => all(box, 'li').filter((li) => !li.hidden).map((li) => all(li, 'p')[1].textContent);
  assert.deepStrictEqual(all(box, 'li').map((li) => all(li, 'p')[1].textContent), ['a.tags', 'b.pov', 'c.zoom']);
  assert.deepStrictEqual(all(author, 'option').map((o) => [o.attrs.value, o.textContent]), [['', 'All authors'], ['me', 'me'], ['you', 'you']]);
  assert.strictEqual(count.textContent, '3 plugins');
  assert.ok(none.hidden);

  search.value = 'camera';
  search.listeners.input();
  assert.deepStrictEqual(shown(), ['c.zoom']);
  assert.strictEqual(count.textContent, '1 of 3 plugins');

  search.value = '';
  author.value = 'me';
  author.listeners.change();
  assert.deepStrictEqual(shown(), ['a.tags', 'b.pov']);
  assert.strictEqual(count.textContent, '2 of 3 plugins');

  search.value = 'camera';
  search.listeners.input();
  assert.deepStrictEqual(shown(), []);
  assert.ok(!none.hidden);
  assert.strictEqual(count.textContent, '0 of 3 plugins');
});
