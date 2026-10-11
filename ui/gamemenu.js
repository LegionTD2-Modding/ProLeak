// The menu Escape opens in a match is the game's "gamemenu" view, and the game shows its main
// menu's wallpaper behind every view but the match itself, which hides the match. While that menu
// shows, ProLeak draws the wallpaper at the opacity of its game_menu_opacity setting (from 0, the
// match in full view, to 1, the game's own look).
var ProLeakGameMenu = (function () {
  'use strict';
  var StyleId = 'proleak-gamemenu';

  // The style the page needs for a view and an opacity: none outside the game menu, or at full
  // opacity.
  function rule(view, opacity) {
    if (view !== 'gamemenu' || !(opacity < 1)) { return ''; }
    return '#WallpaperApp{opacity:' + opacity + '}';
  }

  function create(doc) {
    var view = '';
    var opacity = 1;
    function apply() {
      var style = doc.getElementById(StyleId);
      if (!style) {
        style = doc.createElement('style');
        style.id = StyleId;
        (doc.head || doc.body).appendChild(style);
      }
      style.textContent = rule(view, opacity);
    }
    return {
      view: function (v) { view = String(v).toLowerCase(); apply(); },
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
