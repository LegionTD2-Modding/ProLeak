// The menu Escape opens in a match is the game's "gamemenu" view, and the game shows its main
// menu's wallpaper behind every view but the match itself, which hides the match. The views
// opened from that menu (settings, Mods and the others) keep it as their root until the match or
// the main menu loads again. While that root holds, ProLeak draws the background from its
// game_menu_opacity setting: at 1 the wallpaper, as the game draws it; below, the wallpaper's
// black base alone (the colour of the diagonal lines each menu draws) at that opacity, down to
// only the lines at 0.
//
// The rules stay in the page and apply under a class on the root element, set while the game
// menu's root holds. The game builds the wallpaper again each time a menu opens over the match, so
// the class is set before the wallpaper exists, and the page styles it as it appears.
var ProLeakGameMenu = (function () {
  'use strict';
  var StyleId = 'proleak-gamemenu';
  var Shown = 'proleak-gamemenu';
  // The views that set the game's menu root; every other view keeps the root it opened from.
  var Roots = { game: true, gamemenu: true, launcher: true, gateway: true };
  // Views that stage a 3D preview in the match's own scene (the codex lights it and puts a backdrop
  // behind its unit): they keep the game's wallpaper, which covers that staging.
  var Staged = { codex: true };

  // The style for an opacity: none at full opacity, the game's own look.
  function rule(opacity) {
    var under = 'html.' + Shown + ' #WallpaperApp';
    if (!(opacity < 1)) { return ''; }
    if (!(opacity > 0)) { return under + '{display:none}'; }
    return under + '{opacity:' + opacity + '}' + under + '>.menu-backer{display:none}';
  }

  // Whether a view over a menu root shows the match behind it.
  function shown(root, view) {
    return root === 'gamemenu' && view !== 'game' && !Staged[view];
  }

  function create(doc) {
    var root = '';
    var view = '';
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
      if (shown(root, view)) { names.push(Shown); }
      var next = names.join(' ');
      if (html.className !== next) { html.className = next; }
    }
    style('');
    return {
      view: function (v) {
        view = String(v).toLowerCase();
        if (Roots[view]) { root = view; }
        mark();
      },
      opacity: function (o) {
        if (typeof o !== 'number' || !(o >= 0 && o <= 1)) { return; }
        style(rule(o));
      },
    };
  }

  return { create: create, rule: rule, shown: shown };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakGameMenu; }
