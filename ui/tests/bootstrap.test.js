'use strict';
const test = require('node:test');
const assert = require('node:assert');

// The page logs a handler that throws and goes on; here that fails the test whose message did it.
const log = console.log;
console.log = (...args) => {
  if (typeof args[0] === 'string' && args[0].startsWith('ProLeak UI: ')) { throw new Error(args[0]); }
  log(...args);
};

// The game page, reduced to what bootstrap.js touches. The game's own loadView listener is
// registered first, as on the real page, and records the credits menu it would render.
function loadBootstrap(opts) {
  const listeners = {};
  const triggered = [];
  const sent = [];
  const seen = [];
  const classes = [];
  global.window = global;
  const windowEvents = {};
  global.addEventListener = (name, fn) => { (windowEvents[name] = windowEvents[name] || []).push(fn); };
  global.engine = {
    on: (name, fn) => { (listeners[name] = listeners[name] || []).push(fn); },
    trigger: (name, ...args) => {
      triggered.push([name, ...args]);
      (listeners[name] || []).forEach((fn) => fn(...args));
    },
    call: (name, json) => sent.push(name === 'ProLeakCall' ? JSON.parse(json) : [name]),
  };
  global.globalState = { currentView: '', isInGame: !!(opts && opts.inGame) };
  global.creditsMenu = [{ menuId: 1, name: 'Main Credits' }];
  global.getLocalizedMenuTitle = (view) => 'game:' + view;
  global.bindings = { goBack: () => engine.trigger('loadView', 'launcher') };
  global.React = {
    createElement: (type, props, ...children) => ({ type, props: props || {}, children }),
    createClass: (spec) => { classes.push(spec); return spec; },
  };
  global.ProLeakRender = { page: () => ({}) };
  global.ProLeakMenu = require('../menu.js');
  global.ProLeakPanels = require('../panels.js');
  const logoCalls = [];
  global.ProLeakLogo = { create: () => ({ show: (r) => logoCalls.push(['show', r]), hide: (r) => logoCalls.push(['hide', r]),
    stickersChanged: () => logoCalls.push(['stickers']) }), layers: () => [] };
  engine.on('loadView', (v) => { globalState.currentView = v; seen.push([v, global.creditsMenu]); });
  engine.on('refreshGuildWarActive', (on) => { globalState.guildWarActive = on; });
  delete require.cache[require.resolve('../bootstrap.js')];
  require('../bootstrap.js');
  const toPage = (m) => engine.trigger('proleak', JSON.stringify(m));
  const openPage = (id, title) => {
    toPage({ op: 'page.set', id, title, tree: { type: 'column', children: [] } });
    toPage({ op: 'page.open', id });
  };
  return { triggered, sent, seen, classes, toPage, openPage, logoCalls, windowEvents, listeners };
}

test('the page reports ready once loaded', () => {
  const b = loadBootstrap();
  assert.deepStrictEqual(b.sent[0], { op: 'ready' });
});

test('a page opens inside the game credits frame with its own title', () => {
  const b = loadBootstrap();
  const original = global.creditsMenu;
  b.openPage('a.b/p', 'Smoke check');
  const [view, menu] = b.seen[b.seen.length - 1];
  assert.strictEqual(view, 'credits');
  assert.strictEqual(menu.length, 1);
  assert.strictEqual(menu[0].displayName, 'Smoke check');
  assert.strictEqual(global.creditsMenu, original);
  assert.strictEqual(window.ProLeak.open, 'a.b/p');
  assert.strictEqual(getLocalizedMenuTitle('credits'), 'Smoke check');
});

test('Back from a page closes it and the game credits title comes back', () => {
  const b = loadBootstrap();
  b.openPage('a.b/p', 'P');
  engine.trigger('escape');
  bindings.goBack();
  assert.strictEqual(window.ProLeak.open, null);
  assert.ok(b.sent.some((m) => m.op === 'page.closed' && m.page === 'a.b/p'));
  assert.strictEqual(getLocalizedMenuTitle('credits'), 'game:credits');
});

test('Back from a page opened on another page goes back to that page, then to the menu', () => {
  const b = loadBootstrap();
  b.openPage('core/mods', 'Mods');
  b.openPage('core/mods.settings.x', 'X settings');
  bindings.goBack();
  assert.strictEqual(window.ProLeak.open, 'core/mods');
  assert.strictEqual(getLocalizedMenuTitle('credits'), 'Mods');
  assert.ok(b.sent.some((m) => m.op === 'page.closed' && m.page === 'core/mods.settings.x'));
  assert.ok(b.sent.some((m) => m.op === 'page.shown' && m.page === 'core/mods'));
  bindings.goBack();
  assert.strictEqual(window.ProLeak.open, null);
  assert.deepStrictEqual(b.triggered[b.triggered.length - 1], ['loadView', 'launcher']);
});

test('a page opened from the menu after leaving another goes back to the menu', () => {
  const b = loadBootstrap();
  b.openPage('core/mods', 'Mods');
  b.openPage('core/mods.settings.x', 'X settings');
  engine.trigger('loadView', 'launcher');
  b.openPage('core/mods.settings.x', 'X settings');
  bindings.goBack();
  assert.strictEqual(window.ProLeak.open, null);
});

test('ClosingAnOpenPageOnUnload', () => {
  const b = loadBootstrap();
  b.openPage('a.b/p', 'P');
  b.toPage({ op: 'page.remove', id: 'a.b/p' });
  assert.strictEqual(window.ProLeak.open, null);
  assert.deepStrictEqual(b.triggered[b.triggered.length - 1], ['loadView', 'launcher']);
  assert.ok(b.sent.some((m) => m.op === 'page.closed' && m.page === 'a.b/p'));
  assert.ok(!('a.b/p' in window.ProLeak.pages));
});

test('removing a page that is not open leaves the view alone', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'page.set', id: 'a.b/q', title: 'Q', tree: { type: 'column', children: [] } });
  const before = b.triggered.length;
  b.toPage({ op: 'page.remove', id: 'a.b/q' });
  assert.strictEqual(b.triggered.length, before + 1);   // only the 'proleak' message itself
});

test('widget updates redraw the mounted page', () => {
  const b = loadBootstrap();
  b.openPage('a.b/p', 'P');
  const host = b.classes[b.classes.length - 1];
  let draws = 0;
  const instance = { props: { id: 'a.b/p' }, forceUpdate: () => { draws++; } };
  host.componentDidMount.call(instance);
  b.toPage({ op: 'widget.update', page: 'a.b/p', wid: 'x', props: { value: 1 } });
  b.toPage({ op: 'page.set', id: 'a.b/p', title: 'P', tree: { type: 'column', wid: 'x', props: {}, children: [] } });
  assert.strictEqual(draws, 1);
  host.componentWillUnmount.call(instance);
});

test('a page draws again once the game\'s frame shows the tab it was mounted in', async () => {
  const b = loadBootstrap();
  let host = null;
  let draws = 0;
  const instance = { props: { id: 'core/mods' }, forceUpdate: () => { draws++; } };
  // As in the game: the frame mounts the page in a hidden tab, then shows that tab, before ProLeak
  // hears the view load.
  b.listeners.loadView.unshift((v) => {
    if (v !== 'credits') { return; }
    host = b.classes[b.classes.length - 1];
    host.componentDidMount.call(instance);
    engine.trigger('activateSubmenu', 1, true);
  });
  b.openPage('core/mods', 'Mods');
  assert.strictEqual(draws, 0);
  await new Promise((r) => setTimeout(r, 0));
  assert.strictEqual(draws, 1);
  // A tab hidden, or one shown while no page is open, draws nothing.
  engine.trigger('activateSubmenu', 1, false);
  bindings.goBack();
  engine.trigger('activateSubmenu', 1, true);
  await new Promise((r) => setTimeout(r, 0));
  assert.strictEqual(draws, 1);
  host.componentWillUnmount.call(instance);
});

test('a page set again keeps each tab where it was scrolled', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'page.set', id: 'core/mods', title: 'Mods', tree: { type: 'tabs', children: [] } });
  window.ProLeak.pages['core/mods'].scroll = { 'tabs0/Recordings': 420 };
  b.toPage({ op: 'page.set', id: 'core/mods', title: 'Mods', tree: { type: 'tabs', children: [] } });
  assert.deepStrictEqual(window.ProLeak.pages['core/mods'].scroll, { 'tabs0/Recordings': 420 });
});

test('a page set again keeps what it measured: how many rows fit and the tallest row', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'page.set', id: 'core/mods', title: 'Mods', tree: { type: 'tabs', children: [] } });
  window.ProLeak.pages['core/mods'].fits = { recordings: 6 };
  window.ProLeak.pages['core/mods'].tallest = { recordings: 148 };
  window.ProLeak.pages['core/mods'].fitAt = { recordings: '1200x700' };
  b.toPage({ op: 'page.set', id: 'core/mods', title: 'Mods', tree: { type: 'tabs', children: [] } });
  assert.deepStrictEqual(window.ProLeak.pages['core/mods'].fits, { recordings: 6 });
  assert.deepStrictEqual(window.ProLeak.pages['core/mods'].tallest, { recordings: 148 });
  assert.deepStrictEqual(window.ProLeak.pages['core/mods'].fitAt, { recordings: '1200x700' });
});

test('a toast uses the launcher notification outside a game and the game feed inside one', () => {
  const menu = loadBootstrap();
  menu.toPage({ op: 'toast', header: 'H', text: 'T', seconds: 2 });
  assert.deepStrictEqual(menu.triggered[menu.triggered.length - 1], ['displayClientNotification', 'H', 'T', 2]);
  const game = loadBootstrap({ inGame: true });
  game.toPage({ op: 'toast', header: 'H', text: 'T', seconds: 2 });
  assert.deepStrictEqual(game.triggered[game.triggered.length - 1], ['displayGameText', 'H', 'T', 2000]);
  game.toPage({ op: 'toast', header: '', text: 'T', seconds: 2, image: 'icons/Leaked.png' });
  assert.deepStrictEqual(game.triggered[game.triggered.length - 1], ['displayGameTextWithImage', '', 'T', 2000, 'icons/Leaked.png']);
});

test('a toast shows the game colour markup in colour, as the game feed shows it', () => {
  const game = loadBootstrap({ inGame: true });
  game.toPage({ op: 'toast', header: '|c(60cbdd):Weekly|r', text: 'Your score of |c(FFFF00):55|r did not beat |c(ffe991):Tommy|r.', seconds: 2 });
  assert.deepStrictEqual(game.triggered[game.triggered.length - 1], ['displayGameText', "<span style='color: #60cbdd'>Weekly</span>",
    "Your score of <span style='color: #FFFF00'>55</span> did not beat <span style='color: #ffe991'>Tommy</span>.", 2000]);
  const menu = loadBootstrap();
  menu.toPage({ op: 'toast', header: 'H', text: 'a |c(8ff110):b|r', seconds: 2 });
  assert.deepStrictEqual(menu.triggered[menu.triggered.length - 1], ['displayClientNotification', 'H', "a <span style='color: #8ff110'>b</span>", 2]);
});

test('a toast keeps the line breaks of its text in the menus and in a game', () => {
  const notes = '- Fixed Mimics\n- Fixed icons\r\n- Fixed |c(8ff110):two\nlines|r';
  const shown = "- Fixed Mimics<br>- Fixed icons<br>- Fixed <span style='color: #8ff110'>two<br>lines</span>";
  const menu = loadBootstrap();
  menu.toPage({ op: 'toast', header: 'Unit view updated to 0.4.0', text: notes, seconds: 15, until_closed: true, tone: 'update' });
  assert.strictEqual(menu.triggered[menu.triggered.length - 1][2], shown);
  menu.toPage({ op: 'toast', header: 'H', text: notes, seconds: 2 });
  assert.strictEqual(menu.triggered[menu.triggered.length - 1][2], shown);
  const game = loadBootstrap({ inGame: true });
  game.toPage({ op: 'toast', header: 'H', text: notes, seconds: 2 });
  assert.strictEqual(game.triggered[game.triggered.length - 1][2], shown);
});

test('a toast shows HTML in its header and text as plain text', () => {
  const name = '<img src=x onerror="alert(1)">';
  const shown = '&lt;img src=x onerror=&quot;alert(1)&quot;&gt;';
  const menu = loadBootstrap();
  for (const tone of [undefined, 'error', 'update']) {
    menu.toPage({ op: 'toast', header: name, text: 'You joined ' + name, seconds: 2, tone });
    assert.deepStrictEqual(menu.triggered[menu.triggered.length - 1].slice(1, 3), [shown, 'You joined ' + shown]);
  }
  const game = loadBootstrap({ inGame: true });
  game.toPage({ op: 'toast', header: name, text: '|c(8ff110):' + name + '|r', seconds: 2 });
  assert.deepStrictEqual(game.triggered[game.triggered.length - 1].slice(1, 3), [shown, "<span style='color: #8ff110'>" + shown + '</span>']);
});

test('an update card wears a calm green, not the error red', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'toast', header: 'Unit view updated to 0.4.0', text: 'Adds a free camera.', seconds: 15, until_closed: true, tone: 'update' });
  const [name, header, text, seconds, card, title] = b.triggered[b.triggered.length - 1];
  assert.deepStrictEqual([name, header, text, seconds], ['displayClientNotificationWithStyle', 'Unit view updated to 0.4.0', 'Adds a free camera.', 86400]);
  assert.strictEqual(card.backgroundColor, 'rgba(22, 110, 56, 0.95)');
  assert.strictEqual(card.width, '600px');
  assert.strictEqual(title.color, 'white');
  assert.ok(!text.includes('proleak-restart'));
});

test('a ProLeak update card carries a restart button that asks C# to restart', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'toast', header: 'ProLeak updated to 0.4.0', text: 'Restart the game to use it.', seconds: 15, until_closed: true,
    tone: 'update', restart: 'Restart <now>' });
  const text = b.triggered[b.triggered.length - 1][2];
  assert.ok(text.startsWith('Restart the game to use it.<div class="proleak-card-actions">'));
  assert.ok(text.includes('class="button proleak-small proleak-good proleak-restart">Restart &lt;now&gt;</div>'));
  const press = (className, button) => b.windowEvents.mousedown.forEach((fn) => fn({ target: { className }, button }));
  press('content', 0);
  press('button proleak-small proleak-good proleak-restart', 2);
  assert.ok(!b.sent.some((m) => m.op === 'core.restart'));
  press('button proleak-small proleak-good proleak-restart', 0);
  assert.deepStrictEqual(b.sent[b.sent.length - 1], { op: 'core.restart', id: 'core/restart' });
});

test('a card kept until closed stays a day, and an error card is red', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'toast', header: 'H', text: 'T', seconds: 8, until_closed: true });
  assert.deepStrictEqual(b.triggered[b.triggered.length - 1], ['displayClientNotification', 'H', 'T', 86400]);
  b.toPage({ op: 'toast', header: 'ProLeak failed to load', text: 'T', seconds: 8, until_closed: true, tone: 'error' });
  const [name, header, text, seconds, card, title] = b.triggered[b.triggered.length - 1];
  assert.deepStrictEqual([name, header, text, seconds], ['displayClientNotificationWithStyle', 'ProLeak failed to load', 'T', 86400]);
  assert.strictEqual(card.backgroundColor, 'rgba(144, 0, 0, 0.75)');
  assert.strictEqual(title.color, 'white');
});

test('a popup removed on unload is hidden only while it is the one showing', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'popup', id: 'a.b/popup/1', title: 't', text: 'x', buttons: ['OK'] });
  b.toPage({ op: 'popup.remove', id: 'a.b/popup/2' });
  assert.ok(!b.triggered.some((t) => t[0] === 'hidePopup'));
  b.toPage({ op: 'popup.remove', id: 'a.b/popup/1' });
  assert.ok(b.triggered.some((t) => t[0] === 'hidePopup'));
});

test('a popup draws its title, text and buttons as text, with coloured stretches and line breaks', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'popup', id: 'a.b/popup/1', title: '<i>t</i>', text: 'a <img src=x onerror=boom()>\n|c(ff0000):red|r', buttons: ['<b>OK</b>'] });
  const [, title, text, , items] = b.triggered.find((t) => t[0] === 'loadPopupExplicit');
  assert.strictEqual(title, '&lt;i&gt;t&lt;/i&gt;');
  assert.strictEqual(text, "a &lt;img src=x onerror=boom()&gt;<br><span style='color: #ff0000'>red</span>");
  assert.strictEqual(items[0].displayName, '&lt;b&gt;OK&lt;/b&gt;');
});

test('menu items survive the game replacing its menu functions', () => {
  global.getInGameMenu = () => [{ name: 'resume', displayName: 'Resume' }];
  const b = loadBootstrap();
  b.toPage({ op: 'menu.add', menu: 'game', item: { id: 'core/menu/1', label: 'Mods' } });
  // forceReloadView runs the game's loadConfig again, which assigns fresh menu functions.
  global.getInGameMenu = () => [{ name: 'resume', displayName: 'Resume' }, { name: 'quit', displayName: 'Quit' }];
  const names = getInGameMenu().map((it) => it && it.displayName);
  assert.deepStrictEqual(names, ['Resume', 'Quit', 'Mods']);
});

test('several menu items added together reload the menu once', async () => {
  const b = loadBootstrap();
  engine.trigger('loadView', 'launcher');
  const reloads = () => b.triggered.filter((t) => t[0] === 'loadView' && t[1] === 'launcher').length;
  const before = reloads();
  b.toPage({ op: 'menu.add', menu: 'main', item: { id: 'a.b/menu/1', label: 'One' } });
  b.toPage({ op: 'menu.add', menu: 'main', item: { id: 'a.b/menu/2', label: 'Two' } });
  b.toPage({ op: 'menu.add', menu: 'main', item: { id: 'a.b/menu/3', label: 'Three' } });
  await new Promise((r) => setTimeout(r, 5));
  assert.strictEqual(reloads() - before, 1);
});

test('a unit menu opens in the game context menu where the click was, and a pick is reported', () => {
  const b = loadBootstrap({ inGame: true });
  const calls = [];
  global.innerWidth = 1000;
  global.innerHeight = 500;
  global.openContextMenu = (target, header, getActions, left, top, flipY) => calls.push({ header, actions: getActions(), left, top, flipY });
  b.toPage({ op: 'unitmenu.open', id: 'core/unitmenu/3', header: 'Mudman', x: 0.25, y: 0.75,
    items: [{ id: 'core/unitmenu/1', label: 'First <b>person</b>' }, { id: 'core/unitmenu/2', label: 'Third person' }] });
  assert.strictEqual(calls.length, 1);
  const menu = calls[0];
  assert.deepStrictEqual([menu.header, menu.left, menu.top], ['Mudman', 250, 125]);
  assert.deepStrictEqual(menu.actions.map((a) => a.displayName), ['First &lt;b&gt;person&lt;/b&gt;', 'Third person']);
  // The game's buttons read their name on hover.
  assert.ok(menu.actions.every((a) => typeof a.name === 'string' && a.name.length > 0));
  menu.actions[1].behavior();
  assert.deepStrictEqual(b.sent[b.sent.length - 1], { op: 'unitmenu.pick', id: 'core/unitmenu/2' });
});

test('without the game context menu a unit menu is skipped, never thrown', () => {
  const b = loadBootstrap({ inGame: true });
  delete global.openContextMenu;
  b.toPage({ op: 'unitmenu.open', id: 'core/unitmenu/3', header: 'Mudman', x: 0.5, y: 0.5, items: [] });
  assert.ok(true);
});

test('the Mods page shows the logo while it is open, other pages do not', () => {
  const b = loadBootstrap();
  b.openPage('core/mods', 'Mods');                              // pages are named by owner
  assert.deepStrictEqual(b.logoCalls, [['show', 'mods']]);
  engine.trigger('loadView', 'launcher');
  assert.deepStrictEqual(b.logoCalls, [['show', 'mods'], ['hide', 'mods']]);
  b.openPage('a.b/p', 'Smoke check');
  assert.deepStrictEqual(b.logoCalls.length, 2);
});

test('the host shows the logo while a local game loads', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'logo.loading', id: 'core/logo', show: true });
  b.toPage({ op: 'logo.loading', id: 'core/logo', show: false });
  assert.deepStrictEqual(b.logoCalls, [['show', 'loading'], ['hide', 'loading']]);
});

test('the loading popup shows and goes as the host says', () => {
  const b = loadBootstrap();
  const sets = [];
  global.ProLeakLoading = { create: () => ({ set: (m) => sets.push([m.show, m.startup]) }) };
  try {
    b.toPage({ op: 'loading', id: 'core/loading', show: true, startup: true });
    b.toPage({ op: 'loading', id: 'core/loading', show: true, startup: false });
    b.toPage({ op: 'loading', id: 'core/loading', show: false, startup: false });
  } finally {
    delete global.ProLeakLoading;
  }
  assert.deepStrictEqual(sets, [[true, true], [true, false], [false, false]]);
  assert.deepStrictEqual(b.logoCalls, []);
});

test('the loading screen redrawing its stickers, or the window resizing, moves the bot helmets', () => {
  const b = loadBootstrap();
  engine.trigger('refreshLoadingSticker', {});
  engine.trigger('refreshLoadingStickerProgress', 2, 0.5);
  b.windowEvents.resize.forEach((fn) => fn());
  engine.trigger('refreshLoadingProgress', 0.5, '');
  assert.deepStrictEqual(b.logoCalls, [['stickers'], ['stickers'], ['stickers']]);
});

test('the show-last-end-screen button also tells ProLeak, and still reaches the game', () => {
  // The game opens the last end screen only with a saved game id, which a ProLeak game leaves blank.
  const b = loadBootstrap();
  engine.call('OnTryShowPostGameStats');
  assert.deepStrictEqual(b.sent.slice(-2), [{ op: 'postgame.reopen' }, ['OnTryShowPostGameStats']]);
});

test('other game calls pass as they are', () => {
  const b = loadBootstrap();
  const before = b.sent.length;
  engine.call('OnSomethingElse');
  assert.deepStrictEqual(b.sent.slice(before), [['OnSomethingElse']]);
});

test('the playback bar follows what ProLeak sends', () => {
  const sets = [];
  global.ProLeakPlaybar = { create: () => ({ set: (m) => sets.push(m) }) };
  const b = loadBootstrap();
  global.document = { body: { className: 'game' } };
  b.toPage({ op: 'playback.bar', id: 'core/playback', show: true, buttons: ['pause'], rate: 1 });
  assert.deepStrictEqual(sets.map((m) => m.show), [true]);
  // While the replay plays, the HUD is a replay's.
  assert.strictEqual(document.body.className, 'game proleak-replay');
  // Away from the match while the replay goes on (its loading screen, a menu over it): still a replay's.
  b.toPage({ op: 'playback.bar', id: 'core/playback', show: false, replay: true });
  assert.strictEqual(document.body.className, 'game proleak-replay');
  b.toPage({ op: 'playback.bar', id: 'core/playback', show: false });
  assert.strictEqual(document.body.className, 'game');
  delete global.ProLeakPlaybar;
  delete global.document;
});

test('a watched game reaches the boards, the top bar waves and the chat switch; Tab opens every wave', () => {
  const got = [];
  let hooks = null;
  global.ProLeakOverview = { create: (doc, send, engine, redraw, h) => {
    hooks = h;
    return { state: (m) => got.push(['state', m.watching]), players: () => got.push(['players']), key: (m) => got.push(['key', m.key]),
      layout: () => {}, hover: () => {}, advanced: () => false, widest: (w, never) => got.push(['widest', w, never]) };
  } };
  global.ProLeakWaves = { create: () => ({ watching: (on) => got.push(['waves', on]), waves: () => got.push(['wave list']),
    focus: (p) => got.push(['focus', p]), advanced: (on) => got.push(['waves advanced', on]) }) };
  global.ProLeakHudChat = { create: () => ({ set: (on) => got.push(['chat', on]) }) };
  global.ProLeakPlaybar = { create: () => ({ set: () => {} }) };
  const b = loadBootstrap();
  b.toPage({ op: 'overview.shown', id: 'core/overview', shown: false, watching: true });
  b.toPage({ op: 'overview.players', id: 'core/overview', players: [] });
  b.toPage({ op: 'overview.waves', id: 'core/overview', waves: [] });
  b.toPage({ op: 'overview.key', id: 'core/overview', key: 'tab' });
  b.toPage({ op: 'playback.bar', id: 'core/playback', show: true, widest: { gold: 100 }, empty: ['rerolls'] });
  hooks.advanced(true);
  hooks.focus(3, {}, {});
  assert.deepStrictEqual(got, [['state', true], ['waves', true], ['chat', true], ['players'], ['wave list'], ['key', 'tab'],
    ['widest', { gold: 100 }, ['rerolls']], ['waves advanced', true], ['focus', 3]]);
  // The game's rank pictures are asked for when a rank is drawn: its scripts may come after ProLeak's.
  delete global.getRatingImageSimplified;
  assert.strictEqual(hooks.simpleRatingImage(1650, false), '');
  global.getRatingImageSimplified = (r, classic, loading) => (loading && !classic && r >= 1600 ? 'hud/img/icons/Ranks/Simple/Platinum.png' : '');
  assert.strictEqual(hooks.simpleRatingImage(1650, false), 'hud/img/icons/Ranks/Simple/Platinum.png');
  delete global.getRatingImageSimplified;
  ['ProLeakOverview', 'ProLeakWaves', 'ProLeakHudChat', 'ProLeakPlaybar'].forEach((n) => { delete global[n]; });
});

test('a replay sets the interface as its setting says once, and a jump that starts it again leaves it', () => {
  const got = [];
  global.ProLeakHudChat = { create: () => ({ set: () => {}, start: (hidden) => got.push(hidden) }) };
  global.ProLeakPlaybar = { create: () => ({ set: () => {} }) };
  const b = loadBootstrap();
  const bar = (m) => b.toPage(Object.assign({ op: 'playback.bar', id: 'core/playback', show: true }, m));
  bar({ game: 'a', hide_interface: false });
  bar({ game: 'a', hide_interface: false });
  bar({ game: 'b', hide_interface: null });
  bar({ game: 'c', hide_interface: true });
  bar({ show: false, replay: true });
  assert.deepStrictEqual(got, [false, true]);
  ['ProLeakHudChat', 'ProLeakPlaybar'].forEach((n) => { delete global[n]; });
});

test('the Solo and Co-op screen asks for the modes and shows them after the game cards', () => {
  global.ProLeakCards = require('../cards.js');
  const style = { id: '', textContent: '' };
  global.document = { getElementById: () => null, createElement: () => style, head: { appendChild: () => {} } };
  const b = loadBootstrap();
  global.getTrainingPlayMenu = () => [{ name: 'tutorial', displayName: 'Tutorial' }];
  engine.trigger('loadView', 'training');
  assert.deepStrictEqual(b.sent[b.sent.length - 1], { op: 'modes.want', id: 'core/modes' });
  const shown = b.seen.length;
  b.toPage({ op: 'modes.cards', id: 'core/modes', cards: [
    { id: 'proleak:classic', title: 'ProLeak Local', subtitle: 'Local.', image: '../../proleak/mode-card.gif' },
    { id: 'a.b:rev', title: 'Weekly Revenge', subtitle: 'Attack.', image: '../../proleak/modes/a.b/card.png', hue: 120 },
  ] });
  // New cards draw the screen again, under the game's own title, their hues styled.
  assert.deepStrictEqual(b.seen.slice(shown).map((s) => s[0]), ['training']);
  assert.ok(style.textContent.includes('.proleak-hue-120 .billboard-video-bg'));
  assert.strictEqual(getLocalizedMenuTitle('training'), 'game:training');
  const cards = getTrainingPlayMenu();
  assert.deepStrictEqual(cards.map((c) => [c.displayName, c.description, c.image]), [['Tutorial', undefined, undefined],
    ['ProLeak Local', '<span class="proleak-card-subtitle">Local.</span>', '../../proleak/mode-card.gif'],
    ['Weekly Revenge', '<span class="proleak-card-subtitle">Attack.</span>', '../../proleak/modes/a.b/card.png']]);
  cards[2].behavior();
  assert.deepStrictEqual(b.sent[b.sent.length - 1], { op: 'modes.play', id: 'core/modes', mode: 'a.b:rev' });
  delete global.ProLeakCards;
  delete global.document;
});

test('the ProLeak Local card opens its setup window, and Play there starts the game with the choice', () => {
  global.ProLeakCards = require('../cards.js');
  const b = loadBootstrap();
  const popups = [];
  global.showFullScreenPopup = (el, clickToClose) => popups.push([el, clickToClose]);
  global.EmphasizedMenuButton = function EmphasizedMenuButton() {};
  global.StandardMenuButton = function StandardMenuButton() {};
  global.getTrainingPlayMenu = () => [];
  const setup = { teams: 2, cheats: false, random_spawns: false, special_mode: null, arcade_modes: [], gold_rush: false, income_and_chill: false,
    special_modes: ['giga_mercs'], arcade_mode_names: ['fog'] };
  engine.trigger('loadView', 'training');
  b.toPage({ op: 'modes.cards', id: 'core/modes', cards: [
    { id: 'proleak:classic', title: 'ProLeak Local', subtitle: 'Local.', image: '../../proleak/classic-card.gif', setup }] });
  const [card] = getTrainingPlayMenu();
  assert.ok(card.extraClasses.split(' ').includes('proleak-card-classic'));
  const before = b.sent.length;
  card.behavior();
  // The card plays nothing yet: the window opens, and stays open on a click beside it.
  assert.strictEqual(b.sent.length, before);
  const [[el, clickToClose]] = popups;
  assert.strictEqual(clickToClose, false);
  assert.deepStrictEqual([el.props.setup, el.props.mode], [setup, 'proleak:classic']);
  const window = Object.assign({ props: el.props, setState(c) { Object.assign(this.state, c); } }, el.type);
  window.state = window.getInitialState();
  window.setState({ teams: 4, cheats: true });
  const tree = window.render();
  const play = (function find(n) {
    if (!n || typeof n !== 'object') { return null; }
    if (n.props && n.props.displayName === 'Play') { return n; }
    return [].concat(n.children || [], n.props && n.props.children || []).reduce((got, c) => got || find(c), null);
  }(tree));
  play.props.behavior();
  assert.deepStrictEqual(b.sent[b.sent.length - 1], { op: 'modes.play', id: 'core/modes', mode: 'proleak:classic',
    setup: { teams: 4, cheats: true, random_spawns: false, special_mode: null, arcade_modes: [], gold_rush: false, income_and_chill: false } });
  assert.ok(b.triggered.some((t) => t[0] === 'hideFullScreenPopup'));
  ['showFullScreenPopup', 'EmphasizedMenuButton', 'StandardMenuButton', 'ProLeakCards'].forEach((n) => { delete global[n]; });
});

test('a mode card with options opens its options window, and Play there starts the mode with the values', () => {
  global.ProLeakCards = require('../cards.js');
  const b = loadBootstrap();
  const popups = [];
  global.showFullScreenPopup = (el, clickToClose) => popups.push([el, clickToClose]);
  global.getTrainingPlayMenu = () => [];
  const options = [{ key: 'wave_seconds', type: 'int', label: 'Wave every', subtitle: '', help: '', min: 5, max: 300, choices: [],
    active_if: {}, value: 30 }];
  engine.trigger('loadView', 'training');
  b.toPage({ op: 'modes.cards', id: 'core/modes', cards: [
    { id: 'a.b:swarm', title: 'Swarm', subtitle: 'Waves.', image: 'x.png', options }] });
  const [card] = getTrainingPlayMenu();
  const before = b.sent.length;
  card.behavior();
  assert.strictEqual(b.sent.length, before);
  const [[el, clickToClose]] = popups;
  assert.strictEqual(clickToClose, false);
  assert.deepStrictEqual([el.props.title, el.props.rows, el.props.mode], ['Swarm', options, 'a.b:swarm']);
  const window = Object.assign({ props: el.props, setState(c) { Object.assign(this.state, c); } }, el.type);
  window.state = window.getInitialState();
  const tree = window.render();
  const play = (function find(n) {
    if (!n || typeof n !== 'object') { return null; }
    if (n.props && (n.props.displayName === 'Play' || n.children && n.children[0] === 'Play')) { return n; }
    return [].concat(n.children || [], n.props && n.props.children || []).reduce((got, c) => got || find(c), null);
  }(tree));
  (play.props.behavior || play.props.onMouseDown)();
  assert.deepStrictEqual(b.sent[b.sent.length - 1], { op: 'modes.play', id: 'core/modes', mode: 'a.b:swarm', options: { wave_seconds: 30 } });
  assert.ok(b.triggered.some((t) => t[0] === 'hideFullScreenPopup'));
  ['showFullScreenPopup', 'ProLeakCards'].forEach((n) => { delete global[n]; });
});

test('the same cards again leave the screen as it is, and reopening asks once more', () => {
  global.ProLeakCards = require('../cards.js');
  const b = loadBootstrap();
  global.getTrainingPlayMenu = () => [];
  const cards = [{ id: 'proleak:classic', title: 'ProLeak Local', subtitle: 'Local.', image: '../../proleak/mode-card.gif' }];
  engine.trigger('loadView', 'training');
  b.toPage({ op: 'modes.cards', id: 'core/modes', cards });
  const shown = b.seen.length;
  b.toPage({ op: 'modes.cards', id: 'core/modes', cards });
  assert.strictEqual(b.seen.length, shown);
  const asked = b.sent.filter((m) => m.op === 'modes.want').length;
  engine.trigger('loadView', 'launcher');
  engine.trigger('loadView', 'training');
  assert.strictEqual(b.sent.filter((m) => m.op === 'modes.want').length, asked + 1);
  delete global.ProLeakCards;
});

test('every popup button has a name, which the game reads when the mouse enters it', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'popup', id: 'a.b/popup/1', title: 't', text: 'x', buttons: ['Watch anyway', 'Cancel'] });
  const shown = b.triggered.find((t) => t[0] === 'loadPopupExplicit');
  assert.ok(shown[4].every((it) => typeof it.name === 'string' && it.name.length > 0));
});

test('the loading screen of a game ProLeak serves never says it is a Guild War match', () => {
  const b = loadBootstrap();
  engine.trigger('refreshGuildWarActive', true);
  b.toPage({ op: 'logo.loading', id: 'core/logo', show: true });
  assert.strictEqual(globalState.guildWarActive, false);
  engine.trigger('refreshGuildWarActive', true);
  assert.strictEqual(globalState.guildWarActive, false);
  // An official game afterwards shows the game's own value.
  b.toPage({ op: 'logo.loading', id: 'core/logo', show: false });
  engine.trigger('refreshGuildWarActive', true);
  assert.strictEqual(globalState.guildWarActive, true);
});

test('a page opened on a tab shows that tab', () => {
  const b = loadBootstrap();
  b.toPage({ op: 'page.set', id: 'core/mods', title: 'Mods', tree: { type: 'tabs', children: [] } });
  b.toPage({ op: 'page.open', id: 'core/mods', tab: 'Multiplayer' });
  assert.strictEqual(window.ProLeak.pages['core/mods'].tabs.tabs0, 'Multiplayer');
  // Without a tab it keeps the one chosen.
  b.toPage({ op: 'page.open', id: 'core/mods' });
  assert.strictEqual(window.ProLeak.pages['core/mods'].tabs.tabs0, 'Multiplayer');
});

test('the game menu in a match shows the match through a plain background at the opacity ProLeak sends', () => {
  const styles = {};
  global.document = {
    head: { appendChild: (el) => { styles[el.id] = el; } },
    documentElement: { className: '' },
    getElementById: (id) => styles[id] || null,
    createElement: () => ({ id: '', textContent: '' }),
  };
  global.ProLeakGameMenu = require('../gamemenu.js');
  try {
    const b = loadBootstrap({ inGame: true });
    b.toPage({ op: 'gamemenu.backdrop', id: 'core/gamemenu', opacity: 0.3 });
    assert.strictEqual(styles['proleak-gamemenu'].textContent,
      'html.proleak-gamemenu #ChatApp{display:none}'
      + 'html.proleak-gamemenu #WallpaperApp{opacity:0.3}html.proleak-gamemenu #WallpaperApp>.menu-backer{display:none}');
    engine.trigger('loadView', 'gamemenu');
    assert.strictEqual(document.documentElement.className, 'proleak-gamemenu');
    engine.trigger('loadView', 'game');
    assert.strictEqual(document.documentElement.className, '');
  } finally {
    delete global.ProLeakGameMenu;
    delete global.document;
  }
});

test('the page installs the stop for the game\'s settings sliders', () => {
  const installed = [];
  global.ProLeakSliders = { install: (win) => { installed.push(win); return true; } };
  try {
    loadBootstrap();
    assert.deepStrictEqual(installed, [window]);
  } finally {
    delete global.ProLeakSliders;
  }
});

test('a change of the window size has the open page measure its lists again and a closed one forget', async () => {
  const b = loadBootstrap();
  b.openPage('core/mods', 'Mods');
  b.toPage({ op: 'page.set', id: 'a.b/other', title: 'Other', tree: { type: 'column', children: [] } });
  const open = window.ProLeak.pages['core/mods'];
  const closed = window.ProLeak.pages['a.b/other'];
  closed.fits = { list: 4 };
  closed.tallest = { list: 90 };
  closed.fitAt = { list: '1200x700' };
  let refits = 0;
  open.refit = () => { refits++; };
  b.windowEvents.resize.forEach((fn) => fn());
  b.windowEvents.resize.forEach((fn) => fn());
  assert.deepStrictEqual([closed.fits, closed.tallest, closed.fitAt], [{}, {}, {}]);
  assert.strictEqual(refits, 0);
  await new Promise((r) => setTimeout(r, 250));
  // Once the size settled, once.
  assert.strictEqual(refits, 1);
});

test('only the core puts the lobby in the party bar, and then the bar acts on it and official play locks', () => {
  global.ProLeakParty = require('../party.js');
  global.getPlayMenu = () => [{ name: 'Ranked', disabled: false, disabledTooltip: '' }];
  try {
    const b = loadBootstrap();
    const lobby = { op: 'lobby.party', active: true, lock: true, members: [{ key: '1', steam: '1', playFabId: 'LEAPF', name: 'Lea' }] };
    b.toPage(Object.assign({ id: 'p.x/party' }, lobby));
    engine.call('OnLeaveParty');
    assert.deepStrictEqual(b.sent.at(-1), ['OnLeaveParty']);
    assert.strictEqual(getPlayMenu()[0].disabled, false);
    b.toPage(Object.assign({ id: 'core/party' }, lobby));
    engine.call('OnLeaveParty');
    assert.deepStrictEqual(b.sent.at(-1), { op: 'lobby.party.act', id: 'core/party', action: 'leave' });
    engine.trigger('searchPartyInvite', '');
    assert.deepStrictEqual(b.sent.at(-1), { op: 'lobby.party.act', id: 'core/party', action: 'invite' });
    assert.deepStrictEqual([getPlayMenu()[0].disabled, getPlayMenu()[0].disabledTooltip], [true, 'Leave your ProLeak lobby to play this']);
  } finally {
    delete global.ProLeakParty;
    delete global.getPlayMenu;
  }
});
