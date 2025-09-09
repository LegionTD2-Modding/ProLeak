// Splices plugin menu entries into the game's menu arrays.
var ProLeakMenu = (function () {
  'use strict';

  function isPromo(it) {
    return !!it && it.name === '' && (it.displayName === '' || it.displayName === undefined || it.displayName === null);
  }

  function indexByName(items, name) {
    for (var i = 0; i < items.length; i++) {
      if (items[i] && items[i].name === name) { return i; }
    }
    return -1;
  }

  // Items that stay last: the launcher's promotional tile and the in-game exit buttons.
  var EXITS = { 'Quit': true, 'Return to game': true };

  function trailingStart(items) {
    for (var j = items.length - 1; j >= 0; j--) {
      if (isPromo(items[j])) { return j; }
    }
    var at = items.length;
    while (at > 0 && (!items[at - 1] || EXITS[items[at - 1].name])) { at--; }
    return at;
  }

  function splice(items, entries) {
    var out = items.slice();
    var tail = [];
    var placed = {};            // anchor key -> how many already inserted there
    for (var i = 0; i < entries.length; i++) {
      var e = entries[i];
      var anchor = e.after || e.before;
      var at = anchor ? indexByName(out, anchor) : -1;
      if (at < 0) { tail.push(e.item); continue; }
      var key = (e.after ? 'a:' : 'b:') + anchor;
      var n = placed[key] || 0;
      out.splice(e.after ? at + 1 + n : at, 0, e.item);
      placed[key] = n + 1;
    }
    var where = trailingStart(out);
    Array.prototype.splice.apply(out, [where, 0].concat(tail));
    return out;
  }

  return { splice: splice, isPromo: isPromo };
}());

if (typeof module !== 'undefined') { module.exports = ProLeakMenu; }
