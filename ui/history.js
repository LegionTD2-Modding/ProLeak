// Watch and Share buttons on the rows of the game's match history (Profile, Match History) whose
// game was recorded. C# sends, for a player's history, each recorded row's index and recording;
// the buttons sit side by side on a line of their own at the bottom right of the row, and pressing
// one watches or shares the recording without opening the game's own match details.
var ProLeakHistory = (function () {
  'use strict';
  var Button = 'proleak-history-watch';

  // rowsOnScreen(): the history's row elements in order, as the game draws them.
  function create(doc, send, rowsOnScreen) {
    var recorded = {};   // playFabId -> { row index: file }
    var shown = '';      // the player whose history is on screen

    function press(e) {
      // The row opens the game's match details on mousedown; the button's press stays its own.
      if (e && e.stopPropagation) { e.stopPropagation(); }
      if (e && typeof e.button === 'number' && e.button !== 0) { return; }
      send({ op: 'history.watch', id: 'core/history', file: this.getAttribute('data-file') });
    }

    function place(row, file) {
      var old = null;
      var where = row.querySelector('.game-date') || row;
      for (var i = 0; i < where.children.length; i++) {
        if (where.children[i].className === Button) { old = where.children[i]; }
      }
      if (old && old.getAttribute('data-file') === file) { return; }
      if (old) { where.removeChild(old); }
      if (!file) { return; }
      var b = doc.createElement('span');
      b.className = Button;
      b.setAttribute('data-file', file);
      b.textContent = 'Watch';
      b.addEventListener('mousedown', press);
      where.appendChild(b);
    }

    function decorate() {
      var rows = rowsOnScreen() || [];
      var files = recorded[shown] || {};
      for (var i = 0; i < rows.length; i++) { place(rows[i], files[String(i)] || ''); }
    }

    return {
      // history.recordings from C#.
      set: function (m) {
        recorded[m.playFabId] = m.rows || {};
        decorate();
      },
      // The game shows this player's history.
      show: function (playFabId) {
        shown = playFabId || '';
        decorate();
      },
      decorate: decorate,
    };
  }

  return { create: create };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakHistory; }
