// Runs ProLeak's functions right after the game draws one of its views, or takes it away: each
// named view (one of the game's React classes, a global of the page) gets its componentDidMount,
// componentDidUpdate and componentWillUnmount wrapped once, and a resize of the window runs every
// function too. React looks these methods up on the instance at each mount, update and unmount,
// so wrapping the class's prototype reaches the views already shown as well as the next. A view
// taken away runs them on the next tick, once it has left the page. A function that throws leaves
// the game's view drawn, and its first failure goes to the page's console (the game's log).
var ProLeakRedraw = (function () {
  'use strict';
  var Hooks = ['componentDidMount', 'componentDidUpdate', 'componentWillUnmount'];

  function create(win) {
    var subscribers = {};   // view name -> [fn]
    var wrapped = {};
    var failed = [];        // the functions whose failure was told

    function guarded(name, fn, view) {
      try {
        fn(view);
      } catch (e) {
        if (failed.indexOf(fn) >= 0) { return; }
        failed.push(fn);
        if (win.console && win.console.log) { win.console.log('ProLeak redraw after ' + name + ': ' + e + (e && e.stack ? ' ' + e.stack : '')); }
      }
    }

    function run(name, view) {
      (subscribers[name] || []).slice().forEach(function (fn) { guarded(name, fn, view); });
    }

    function wrap(name) {
      var View = win[name];
      if (wrapped[name] || !View || !View.prototype) { return; }
      wrapped[name] = true;
      Hooks.forEach(function (hook) {
        var own = View.prototype[hook];
        View.prototype[hook] = function () {
          var result = own ? own.apply(this, arguments) : undefined;
          var view = this;
          if (hook === 'componentWillUnmount') { (win.setTimeout || setTimeout)(function () { run(name, null); }, 0); } else { run(name, view); }
          return result;
        };
      });
    }

    // fn runs after each draw of the named views, with the view drawn (null once one is taken
    // away, and on a resize); the function returned stops it.
    function after(names, fn) {
      names.forEach(function (name) {
        (subscribers[name] = subscribers[name] || []).push(fn);
        wrap(name);
      });
      return function () {
        names.forEach(function (name) {
          subscribers[name] = (subscribers[name] || []).filter(function (f) { return f !== fn; });
        });
      };
    }

    if (win.addEventListener) {
      win.addEventListener('resize', function () {
        var all = [];
        Object.keys(subscribers).forEach(function (name) {
          subscribers[name].forEach(function (fn) { if (all.indexOf(fn) < 0) { all.push(fn); } });
        });
        all.forEach(function (fn) { guarded('resize', fn); });
      });
    }

    return { after: after };
  }

  return { create: create };
})();

if (typeof module !== 'undefined') { module.exports = ProLeakRedraw; }
