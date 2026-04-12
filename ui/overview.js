// The HUD of a watched game (a replay, or a game spectated). ProLeak's boards take the place of the
// game's scoreboard and power scores: one under each pane of the overview, one in the seam of two
// panes stacked in a column (the upper pane's players above the column titles, the lower pane's
// below), or one across the bottom of the screen in the standard view. Read top to bottom, a board
// lists the players as their lanes stand left to right. A line holds how the player sends, their
// name, rank and shutdown bounty flame, legion and fighters, then the resources and the rerolls; Q
// puts the legion spells (after the fighters), the leak totals (in the resources' place) and the
// power score. The name, legion and fighters columns have no title. The mouse on a legion shows every
// spell its player chose; on the legion spell's title, the spells everyone chose from; on a line's
// fighters, how many of each kind stand on the player's lane. A replay leaves out the columns the
// recording never fills (the rerolls unless it knows every player's); a game watched live shows the
// rerolls while every player's are known. Each column is as wide as the widest of its entries so far
// this game, on every board; a replay makes it as wide as its widest entry of the whole recording
// from the start. The mouse on a line, or Tab for every line at once, shows the player's fighters
// over their lane, opens their line in full and shows, either side, what they send and the king
// upgrades they buy with an arrow in the colour of the player they send to (left), and an arrow in
// the colour of the player sending to them with what that player sends (right). While the overview
// shows, the minimap, the teammates block and the Ready button's line go, and the game's end banner
// in the middle is hidden: each side shows its own. A thin bar in the boards' title colour parts the
// left panes from the right ones, under everything else on the page.
var ProLeakOverview = (function () {
  'use strict';
  // The end popup's banner: its title sits this far down, over the emblem its header draws.
  var BannerTop = '35.18vh';
  var LookEvery = 250;

  function banners(doc) {
    var found = [];
    var titles = doc.querySelectorAll ? doc.querySelectorAll('div.victory, div.defeat') : [];
    for (var i = 0; i < titles.length; i++) {
      if (titles[i].style && titles[i].style.paddingTop === BannerTop) { found.push(titles[i]); }
    }
    return found;
  }

  function create(doc, every) {
    var timer = null;
    var hidden = [];

    function hide() {
      banners(doc).forEach(function (title) {
        if (hidden.indexOf(title) >= 0) { return; }
        var header = title.parentNode;
        hidden.push(title);
        title.setAttribute('data-proleak-visibility', title.style.visibility || '');
        title.style.visibility = 'hidden';
        if (header && header.style) {
          header.setAttribute('data-proleak-background', header.style.background || '');
          header.style.background = 'none';
        }
      });
    }

    function restore() {
      hidden.forEach(function (title) {
        title.style.visibility = title.getAttribute('data-proleak-visibility') || '';
        var header = title.parentNode;
        if (header && header.style && header.getAttribute('data-proleak-background') !== null) {
          header.style.background = header.getAttribute('data-proleak-background');
        }
      });
      hidden = [];
    }

    return {
      set: function (shown) {
        if (shown && timer === null) {
          hide();
          timer = (every || setInterval)(hide, LookEvery);
        } else if (!shown && timer !== null) {
          clearInterval(timer);
          timer = null;
          restore();
        }
      },
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakOverview; }
