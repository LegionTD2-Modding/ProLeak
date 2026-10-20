// The menu Escape opens in a match is the game's "gamemenu" view, and the game shows its main
// menu's wallpaper behind every view but the match itself, which hides the match. The views
// opened from that menu (settings, Mods and the others) keep it as their root until the match or
// the main menu loads again. While that root holds, ProLeak draws the wallpaper at the opacity of
// its game_menu_opacity setting: at 0 only the diagonal lines each menu draws stay over the match,
// and 1 is the game's own look.
var ProLeakGameMenu = (function () {
  'use strict';
  var StyleId = 'proleak-gamemenu';
  // The views that set the game's menu root; every other view keeps the root it opened from.
  var Roots = { game: true, gamemenu: true, launcher: true, gateway: true };

  // The style the page needs for a menu root, a view and an opacity: none outside the game menu
  // and the views opened from it, or at full opacity.
  function rule(root, view, opacity) {
    if (root !== 'gamemenu' || view === 'game' || !(opacity < 1)) { return ''; }
    return opacity > 0 ? '#WallpaperApp{opacity:' + opacity + '}' : '#WallpaperApp{display:none}';
  }

  function create(doc) {
    var root = '';
    var view = '';
    var opacity = 1;
    function apply() {
      var style = doc.getElementById(StyleId);
      if (!style) {
        style = doc.createElement('style');
        style.id = StyleId;
        (doc.head || doc.body).appendChild(style);
      }
      style.textContent = rule(root, view, opacity);
    }
    return {
      view: function (v) {
        view = String(v).toLowerCase();
        if (Roots[view]) { root = view; }
        apply();
      },
      opacity: function (o) {
        if (typeof o !== 'number' || !(o >= 0 && o <= 1)) { return; }
        opacity = o;
        apply();
      },
    };
  }

  return { create: create, rule: rule };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakGameMenu; }
