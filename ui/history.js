// Watch and Share buttons on the rows of the game's match history (Profile, Match History) whose
// game was recorded. C# sends, for a player's history, each recorded row's index and recording;
// the buttons sit side by side on a line of their own at the bottom right of the row, and pressing
// one watches or shares the recording without opening the game's own match details.
var ProLeakHistory = (function () {
  'use strict';
  var Actions = 'proleak-history-actions';
  var WithActions = 'proleak-has-actions';
  // Each button: its label, its class and the message it sends.
  var Buttons = [['Watch', 'proleak-history-watch', 'history.watch'], ['Share', 'proleak-history-share', 'history.share']];

  // rowsOnScreen(): the history's row elements in order, as the game draws them.
  function create(doc, send, rowsOnScreen) {
    var recorded = {};   // playFabId -> { row index: file }
    var shown = '';      // the player whose history is on screen

    function presser(op, file) {
      return function (e) {
        // The row opens the game's match details on mousedown; the button's press stays its own.
        if (e && e.stopPropagation) { e.stopPropagation(); }
        if (e && typeof e.button === 'number' && e.button !== 0) { return; }
        send({ op: op, id: 'core/history', file: file });
      };
    }

    function place(row, file) {
      var old = null;
      for (var i = 0; i < row.children.length; i++) {
        if (row.children[i].className === Actions) { old = row.children[i]; }
      }
      if (old && old.getAttribute('data-file') === file) { return; }
      if (old) { row.removeChild(old); }
      var others = (row.className || '').split(' ').filter(function (c) { return c && c !== WithActions; });
      row.className = (file ? others.concat([WithActions]) : others).join(' ');
      if (!file) { return; }
      var box = doc.createElement('div');
      box.className = Actions;
      box.setAttribute('data-file', file);
      for (var b = 0; b < Buttons.length; b++) {
        var button = doc.createElement('span');
        button.className = Buttons[b][1];
        button.textContent = Buttons[b][0];
        button.addEventListener('mousedown', presser(Buttons[b][2], file));
        box.appendChild(button);
      }
      row.appendChild(box);
    }

    function decorate() {
      // The Mods page lists recordings in the same markup; its rows are not the history's.
      var rows = Array.prototype.filter.call(rowsOnScreen() || [], function (row) {
        return !/(^| )proleak-match( |$)/.test(row.className);
      });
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
