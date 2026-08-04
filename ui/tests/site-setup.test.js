'use strict';
const test = require('node:test');
const assert = require('node:assert');
const Setup = require('../../docs/javascripts/setup.js');

const DOWNLOAD = 'https://github.com/LegionTD2-Modding/ProLeakInstaller/releases/download/v1.2.0/';
const asset = (name, url) => ({ name, browser_download_url: url === undefined ? DOWNLOAD + name : url });
const release = (...assets) => JSON.stringify({ tag_name: 'v1.2.0', assets });

// The home page's button as a release build writes it.
function link(kind, text, labelled) {
  const attrs = { 'data-pl-setup': kind, href: 'install.md' };
  const label = labelled ? { textContent: text } : null;
  return {
    attrs, textContent: text, label,
    getAttribute: (k) => (k in attrs ? attrs[k] : null),
    setAttribute: (k, v) => { attrs[k] = String(v); },
    querySelector: (s) => (s === '[data-pl-setup-label]' ? label : null),
  };
}

function page(links) {
  return { querySelectorAll: () => links, querySelector: () => links[0] || null };
}

const WINDOWS = { userAgent: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)', platform: 'Win32' };
const LINUX = { userAgent: 'Mozilla/5.0 (X11; Linux x86_64)', platform: 'Linux x86_64' };
const ANDROID = { userAgent: 'Mozilla/5.0 (Linux; Android 14)', platform: 'Linux armv8l' };
const MAC = { userAgent: 'Mozilla/5.0 (Macintosh; Intel Mac OS X 14_0)', platform: 'MacIntel' };

test('each system gets its file of the release, with the version from its name', () => {
  const found = Setup.files(release(asset('ProLeakSetup-1.2.0.exe'), asset('ProLeakSetup-1.2.0-x86_64.AppImage'), asset('notes.txt')));
  assert.deepStrictEqual(found, {
    windows: { name: 'ProLeakSetup-1.2.0.exe', url: DOWNLOAD + 'ProLeakSetup-1.2.0.exe', version: '1.2.0' },
    linux: { name: 'ProLeakSetup-1.2.0-x86_64.AppImage', url: DOWNLOAD + 'ProLeakSetup-1.2.0-x86_64.AppImage', version: '1.2.0' },
  });
});

test('a file served from anywhere else, or no release at all, gives nothing', () => {
  assert.deepStrictEqual(Setup.files(release(asset('ProLeakSetup-1.2.0.exe', 'https://example.com/ProLeakSetup-1.2.0.exe'))), {});
  assert.deepStrictEqual(Setup.files(release(asset('ProLeakSetup-1.2.0.exe', 'javascript:alert(1)'))), {});
  assert.deepStrictEqual(Setup.files(JSON.stringify({ message: 'Not Found' })), {});
  assert.deepStrictEqual(Setup.files(''), {});
});

test('the visitor\'s system: Windows or Linux, never Android or another', () => {
  assert.strictEqual(Setup.system(WINDOWS), 'windows');
  assert.strictEqual(Setup.system(LINUX), 'linux');
  assert.strictEqual(Setup.system({ userAgentData: { platform: 'Windows' }, userAgent: '' }), 'windows');
  assert.strictEqual(Setup.system(ANDROID), null);
  assert.strictEqual(Setup.system(MAC), null);
  assert.strictEqual(Setup.system({}), null);
});

test('with a release, the links name and link its files, and the home page\'s the one for the visitor', () => {
  const found = Setup.files(release(asset('ProLeakSetup-1.2.0.exe'), asset('ProLeakSetup-1.2.0-x86_64.AppImage')));
  const win = link('windows', 'ProLeakSetup.exe');
  const lin = link('linux', 'ProLeakSetup-x86_64.AppImage');
  const home = link('auto', 'Download ProLeak', true);
  Setup.apply(page([win, lin, home]), found, LINUX);
  assert.deepStrictEqual([win.textContent, win.attrs.href], ['ProLeakSetup-1.2.0.exe', DOWNLOAD + 'ProLeakSetup-1.2.0.exe']);
  assert.deepStrictEqual([lin.textContent, lin.attrs.href], ['ProLeakSetup-1.2.0-x86_64.AppImage', DOWNLOAD + 'ProLeakSetup-1.2.0-x86_64.AppImage']);
  assert.deepStrictEqual([home.label.textContent, home.attrs.href, home.attrs.title],
    ['Download ProLeak 1.2.0 for Linux', DOWNLOAD + 'ProLeakSetup-1.2.0-x86_64.AppImage', 'ProLeakSetup-1.2.0-x86_64.AppImage']);
});

test('without a release, or for another system, the links keep what the page gives them', () => {
  const win = link('windows', 'ProLeakSetup.exe');
  const home = link('auto', 'Download ProLeak', true);
  Setup.apply(page([win, home]), {}, WINDOWS);
  assert.deepStrictEqual([win.textContent, win.attrs.href], ['ProLeakSetup.exe', 'install.md']);
  assert.deepStrictEqual([home.label.textContent, home.attrs.href], ['Download ProLeak', 'install.md']);
  const found = Setup.files(release(asset('ProLeakSetup-1.2.0.exe')));
  const mac = link('auto', 'Download ProLeak', true);
  Setup.apply(page([mac]), found, MAC);
  assert.deepStrictEqual([mac.label.textContent, mac.attrs.href], ['Download ProLeak', 'install.md']);
});

test('the release is read once the page has a link for it, and a failed read leaves the page as it is', async () => {
  const asked = [];
  const home = link('auto', 'Download ProLeak', true);
  await Setup.load(page([home]), (url) => { asked.push(url); return Promise.reject(new Error('offline')); }, WINDOWS);
  assert.deepStrictEqual(asked, ['https://api.github.com/repos/LegionTD2-Modding/ProLeakInstaller/releases/latest']);
  assert.strictEqual(home.attrs.href, 'install.md');
  await Setup.load(page([]), () => { asked.push('again'); return Promise.resolve(); }, WINDOWS);
  assert.strictEqual(asked.length, 1);
  const ok = { ok: true, text: () => Promise.resolve(release(asset('ProLeakSetup-1.2.0.exe'))) };
  await Setup.load(page([home]), () => Promise.resolve(ok), WINDOWS);
  assert.strictEqual(home.attrs.href, DOWNLOAD + 'ProLeakSetup-1.2.0.exe');
});
