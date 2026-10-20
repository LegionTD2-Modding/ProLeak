// The menu Escape opens in a match is the game's "gamemenu" view, and the game shows its main
// menu's wallpaper behind every view but the match itself, which hides the match. The views
// opened from that menu (settings, Mods and the others) keep it as their root until the match or
// the main menu loads again. While that root holds, ProLeak draws the background from its
// game_menu_plain and game_menu_opacity settings: plain, the wallpaper's black base alone, the
// colour of the diagonal lines each menu draws; otherwise the wallpaper itself. Either shows at
// the opacity, from 0 (only the lines over the match) to 1.
var ProLeakGameMenu = (function () {
  'use strict';
  var StyleId = 'proleak-gamemenu';
  // The views that set the game's menu root; every other view keeps the root it opened from.
  var Roots = { game: true, gamemenu: true, launcher: true, gateway: true };
  // The wallpaper's pictures: its animation with the still first frame beneath, then an override.
  var Pictures = '#WallpaperApp>.menu-backer{display:none}';
  // That still first frame, which shows through a faded animation.
  var FirstFrame = '#WallpaperApp>.menu-backer:first-child>:last-child{display:none}';

  // The style the page needs for a menu root, a view, an opacity and plain or not: none outside
  // the game menu and the views opened from it, or for the wallpaper at full opacity.
  function rule(root, view, opacity, plain) {
    if (root !== 'gamemenu' || view === 'game') { return ''; }
    if (!(opacity > 0)) { return '#WallpaperApp{display:none}'; }
    var faded = opacity < 1 ? '#WallpaperApp{opacity:' + opacity + '}' : '';
    if (plain) { return faded + Pictures; }
    return faded && faded + FirstFrame;
  }

  function create(doc) {
    var root = '';
    var view = '';
    var opacity = 1;
    var plain = false;
    function apply() {
      var style = doc.getElementById(StyleId);
      if (!style) {
        style = doc.createElement('style');
        style.id = StyleId;
        (doc.head || doc.body).appendChild(style);
      }
      style.textContent = rule(root, view, opacity, plain);
    }
    return {
      view: function (v) {
        view = String(v).toLowerCase();
        if (Roots[view]) { root = view; }
        apply();
      },
      // An opacity outside 0 to 1 keeps the one before.
      backdrop: function (o, p) {
        if (typeof o === 'number' && o >= 0 && o <= 1) { opacity = o; }
        plain = p === true;
        apply();
      },
    };
  }

  return { create: create, rule: rule };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakGameMenu; }
