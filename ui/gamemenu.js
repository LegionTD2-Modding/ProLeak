// The menu Escape opens in a match is the game's "gamemenu" view, and the game shows its main
// menu's wallpaper behind every view but the match itself, which hides the match. The views
// opened from that menu (settings, Mods and the others) keep it as their root until the match or
// the main menu loads again, or the match is left. While that root holds, ProLeak draws the background from its
// game_menu_opacity setting: at 1 the wallpaper, as the game draws it; below, the wallpaper's
// black base alone (the colour of the diagonal lines each menu draws) at that opacity, down to
// only the lines at 0.
//
// The codex keeps the background of the view it opened from, and opened from the match it shows
// the match. Its Units tab loads the match and then the codex again, so the codex there keeps
// showing the match. While the match shows through, ProLeak tells the game (gamemenu.through), which
// keeps the codex's own light off the match.
//
// The game shows its main menu's bottom bar (the social links and the chat) under every view
// but the match and the game menu. While the match shows through, ProLeak hides it.
//
// The rules stay in the page and apply under a class on the root element, set while the match
// shows through. The game builds the wallpaper again each time a menu opens over the match, so
// the class is set before the wallpaper exists, and the page styles it as it appears.
var ProLeakGameMenu = (function () {
  'use strict';
  var StyleId = 'proleak-gamemenu';
  var Shown = 'proleak-gamemenu';
  // The views that set the game's menu root, and those that leave the match (quitting, the
  // loading of another game, its start and its end), whose scene is being taken down or built:
  // every other view keeps the root it opened from.
  var Roots = {
    game: true, gamemenu: true, launcher: true, gateway: true,
    loggingin: true, loading: true, pregame: true, postgame: true,
  };

  var Footer = 'html.' + Shown + ' #ChatApp{display:none}';

  // The style for an opacity: none at full opacity, the game's own look.
  function rule(opacity) {
    var under = 'html.' + Shown + ' #WallpaperApp';
    if (!(opacity < 1)) { return ''; }
    if (!(opacity > 0)) { return under + '{display:none}'; }
    return under + '{opacity:' + opacity + '}' + under + '>.menu-backer{display:none}';
  }

  // Whether a view over a menu root shows the match behind it (the codex aside).
  function shown(root, view) {
    return root === 'gamemenu' && view !== 'game';
  }

  // Whether the codex, opened from a view, shows the match: as that view did, or from the match.
  function codexShown(from, fromShown) {
    return fromShown || from === 'game';
  }

  // send: tells the game whether the match shows through, at each change.
  function create(doc, send) {
    var root = '';
    var view = '';
    var marked = false;
    var faded = false;
    var told = false;
    function style(text) {
      var el = doc.getElementById(StyleId);
      if (!el) {
        el = doc.createElement('style');
        el.id = StyleId;
        (doc.head || doc.body).appendChild(el);
      }
      if (el.textContent !== text) { el.textContent = text; }
    }
    function mark() {
      var html = doc.documentElement;
      var names = String(html.className || '').split(/\s+/).filter(function (n) { return n && n !== Shown; });
      if (marked) { names.push(Shown); }
      var next = names.join(' ');
      if (html.className !== next) { html.className = next; }
    }
    function tell() {
      var through = marked && faded;
      if (through === told) { return; }
      told = through;
      if (send) { send({ op: 'gamemenu.through', id: 'core/gamemenu', on: through }); }
    }
    style(Footer);
    return {
      view: function (v) {
        var from = view;
        view = String(v).toLowerCase();
        if (Roots[view]) { root = view; }
        marked = view === 'codex' ? codexShown(from, marked) : shown(root, view);
        mark();
        tell();
      },
      opacity: function (o) {
        if (typeof o !== 'number' || !(o >= 0 && o <= 1)) { return; }
        style(Footer + rule(o));
        faded = o < 1;
        tell();
      },
    };
  }

  return { create: create, rule: rule, shown: shown, codexShown: codexShown, Footer: Footer };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakGameMenu; }
