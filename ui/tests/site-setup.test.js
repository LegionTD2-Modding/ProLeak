'use strict';
const test = require('node:test');
const assert = require('node:assert');
const Setup = require('../../docs/javascripts/setup.js');

const DOWNLOAD = 'https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/';

// The home page's button as a release build writes it.
function button(attrs) {
  const all = Object.assign({ 'data-pl-setup': 'auto', href: 'install/' }, attrs);
  const label = { textContent: all['data-pl-version'] ? 'Download ProLeak ' + all['data-pl-version'] : 'Download ProLeak' };
  return {
    attrs: all, label,
    getAttribute: (k) => (k in all ? all[k] : null),
    setAttribute: (k, v) => { all[k] = String(v); },
    querySelector: (s) => (s === '[data-pl-setup-label]' ? label : null),
  };
}

const page = (links) => ({ querySelectorAll: () => links });
const released = () => button({
  'data-pl-version': '1.2.0',
  'data-pl-windows': DOWNLOAD + 'ProLeakSetup.exe',
  'data-pl-linux': DOWNLOAD + 'ProLeakSetup-x86_64.AppImage',
});

const WINDOWS = { userAgent: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)', platform: 'Win32' };
const LINUX = { userAgent: 'Mozilla/5.0 (X11; Linux x86_64)', platform: 'Linux x86_64' };
const ANDROID = { userAgent: 'Mozilla/5.0 (Linux; Android 14)', platform: 'Linux armv8l' };
const MAC = { userAgent: 'Mozilla/5.0 (Macintosh; Intel Mac OS X 14_0)', platform: 'MacIntel' };

test('the visitor\'s system: Windows or Linux, never Android or another', () => {
  assert.strictEqual(Setup.system(WINDOWS), 'windows');
  assert.strictEqual(Setup.system(LINUX), 'linux');
  assert.strictEqual(Setup.system({ userAgentData: { platform: 'Windows' }, userAgent: '' }), 'windows');
  assert.strictEqual(Setup.system(ANDROID), null);
  assert.strictEqual(Setup.system(MAC), null);
  assert.strictEqual(Setup.system({}), null);
});

test('the button links the file for the visitor\'s system and names the version and the system', () => {
  const win = released();
  Setup.apply(page([win]), WINDOWS);
  assert.deepStrictEqual([win.label.textContent, win.attrs.href, win.attrs.title, win.attrs['data-pl-os']],
    ['Download ProLeak 1.2.0 for Windows', DOWNLOAD + 'ProLeakSetup.exe', 'ProLeakSetup.exe', 'windows']);
  const lin = released();
  Setup.apply(page([lin]), LINUX);
  assert.deepStrictEqual([lin.label.textContent, lin.attrs.href, lin.attrs['data-pl-os']],
    ['Download ProLeak 1.2.0 for Linux', DOWNLOAD + 'ProLeakSetup-x86_64.AppImage', 'linux']);
});

test('without a file for the system, on another system, or a file from elsewhere, the button stays', () => {
  // Without a release the words and the link stay, and the icon still shows the system.
  const none = button({});
  Setup.apply(page([none]), WINDOWS);
  assert.deepStrictEqual([none.label.textContent, none.attrs.href, none.attrs['data-pl-os']], ['Download ProLeak', 'install/', 'windows']);
  const mac = released();
  Setup.apply(page([mac]), MAC);
  assert.deepStrictEqual([mac.label.textContent, mac.attrs.href, mac.attrs['data-pl-os']], ['Download ProLeak 1.2.0', 'install/', undefined]);
  const elsewhere = button({ 'data-pl-windows': 'https://example.com/ProLeakSetup.exe' });
  Setup.apply(page([elsewhere]), WINDOWS);
  assert.strictEqual(elsewhere.attrs.href, 'install/');
  // Only the setup files' own names, from the latest release.
  const named = button({ 'data-pl-windows': 'https://github.com/LegionTD2-Modding/ProLeak/releases/download/v1.2.0/ProLeakSetup.exe' });
  Setup.apply(page([named]), WINDOWS);
  assert.strictEqual(named.attrs.href, 'install/');
  const other = button({ 'data-pl-windows': DOWNLOAD + 'Other.exe' });
  Setup.apply(page([other]), WINDOWS);
  assert.strictEqual(other.attrs.href, 'install/');
});

// The install page as a build writes it: each system's setup link inside its tab.
function installPage(hrefs) {
  // Radio buttons: checking one unchecks the others.
  const inputs = [{}, {}];
  inputs.forEach((input) => Object.defineProperty(input, 'checked', {
    get() { return this.on === true; },
    set(on) { if (on) { inputs.forEach((other) => { other.on = false; }); } this.on = on; },
  }));
  inputs[0].checked = true;
  const blocks = [{}, {}];
  const set = {
    querySelectorAll: (s) => (s === '.tabbed-content > .tabbed-block' ? blocks : s === '.tabbed-set > input' ? inputs : []),
  };
  const links = {};
  ['windows', 'linux'].forEach((system, i) => {
    blocks[i].closest = (s) => (s === '.tabbed-set' ? set : null);
    links[system] = {
      getAttribute: (k) => (k === 'href' ? hrefs[system] : null),
      closest: (s) => (s === '.tabbed-block' ? blocks[i] : null),
    };
  });
  const section = { scrolled: false, scrollIntoView() { this.scrolled = true; } };
  return {
    inputs, section,
    querySelector: (s) => { const m = /data-pl-setup="(\w+)"/.exec(s); return m ? links[m[1]] || null : null; },
    getElementById: (id) => (id === 'automatic-install' ? section : null),
  };
}

function visit(hash) {
  const loc = { hash, assigned: null, assign(url) { this.assigned = url; } };
  const hist = { replaced: null, replaceState(_, __, url) { this.replaced = url; } };
  return { loc, hist };
}

const RELEASED = { windows: DOWNLOAD + 'ProLeakSetup.exe', linux: DOWNLOAD + 'ProLeakSetup-x86_64.AppImage' };

test('a visit from get.proleak.org downloads the visitor\'s setup file and opens its tab', () => {
  const doc = installPage(RELEASED);
  const { loc, hist } = visit('#get');
  assert.strictEqual(Setup.arrive(doc, LINUX, loc, hist), DOWNLOAD + 'ProLeakSetup-x86_64.AppImage');
  assert.strictEqual(loc.assigned, DOWNLOAD + 'ProLeakSetup-x86_64.AppImage');
  assert.deepStrictEqual([hist.replaced, doc.section.scrolled], ['#automatic-install', true]);
  assert.deepStrictEqual(doc.inputs.map((i) => i.checked), [false, true]);
  const win = visit('#get');
  Setup.arrive(installPage(RELEASED), WINDOWS, win.loc, win.hist);
  assert.strictEqual(win.loc.assigned, DOWNLOAD + 'ProLeakSetup.exe');
});

test('without #get, a release file, or a known system, nothing downloads', () => {
  const plain = visit('');
  assert.strictEqual(Setup.arrive(installPage(RELEASED), WINDOWS, plain.loc, plain.hist), null);
  assert.deepStrictEqual([plain.loc.assigned, plain.hist.replaced], [null, null]);
  // A build without a release keeps the links to the release page: the page still moves to the install.
  const unreleased = visit('#get');
  const doc = installPage({ windows: 'https://github.com/LegionTD2-Modding/ProLeak/releases/latest', linux: '' });
  assert.strictEqual(Setup.arrive(doc, WINDOWS, unreleased.loc, unreleased.hist), null);
  assert.deepStrictEqual([unreleased.loc.assigned, unreleased.hist.replaced, doc.section.scrolled], [null, '#automatic-install', true]);
  const mac = visit('#get');
  assert.strictEqual(Setup.arrive(installPage(RELEASED), MAC, mac.loc, mac.hist), null);
  assert.strictEqual(mac.loc.assigned, null);
  const elsewhere = visit('#get');
  Setup.arrive(installPage({ windows: 'https://example.com/ProLeakSetup.exe' }), WINDOWS, elsewhere.loc, elsewhere.hist);
  assert.strictEqual(elsewhere.loc.assigned, null);
});
