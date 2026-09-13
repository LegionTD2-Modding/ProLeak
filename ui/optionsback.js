// The game's options ask "Go back without saving?" at Back whatever was changed. ProLeak keeps
// each option as the game last set it (loadOptions, setOptionsValue) and lets Back go without the
// question while every option still holds that value; once one differs, the game asks as before.
var ProLeakOptionsBack = (function () {
  'use strict';
  var Question = 'go_back_without_saving';

  // win: the game's page (its options, loc and loadPopupYesCancel); engine: its event hub.
  function install(win, engine) {
    var saved = null;

    function keep() {
      var now = win.options || {};
      saved = saved || {};
      for (var key in now) {
        if (Object.prototype.hasOwnProperty.call(now, key)) { saved[key] = String(now[key]); }
      }
    }

    // After the game's own listeners: the options then hold what the game set.
    engine.on('loadOptions', function () { saved = null; keep(); });
    engine.on('setOptionsValue', function (key) {
      if (saved === null) { return; }
      saved[key] = String((win.options || {})[key]);
    });

    function unchanged() {
      if (saved === null) { return false; }
      var now = win.options || {};
      for (var key in now) {
        if (!Object.prototype.hasOwnProperty.call(now, key)) { continue; }
        if (!Object.prototype.hasOwnProperty.call(saved, key) || saved[key] !== String(now[key])) { return false; }
      }
      return true;
    }

    var ask = win.loadPopupYesCancel;
    if (typeof ask !== 'function') { return { unchanged: unchanged }; }
    win.loadPopupYesCancel = function (title, text, yes) {
      var question = typeof win.loc === 'function' ? win.loc(Question, 'Go back without saving?') : 'Go back without saving?';
      if (title === question && unchanged() && typeof yes === 'function') {
        yes();
        return;
      }
      return ask.apply(this, arguments);
    };
    return { unchanged: unchanged };
  }

  return { install: install };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakOptionsBack; }
