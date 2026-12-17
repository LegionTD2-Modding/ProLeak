// The game ids page gets a search box and a kind list above its table, which hide the rows that
// do not match as the reader types or picks.
var ProLeakIds = (function () {
  "use strict";

  function element(doc, tag, className, text) {
    var e = doc.createElement(tag);
    if (className) { e.className = className; }
    if (text !== undefined) { e.textContent = text; }
    return e;
  }

  // Whether a row stays shown: every word of `query` is in its text (case ignored), and `kind`
  // is empty or its kind.
  function matches(row, query, kind) {
    if (kind && row.kind !== kind) { return false; }
    var haystack = row.text.toLowerCase();
    return String(query || "").toLowerCase().split(/\s+/).every(function (word) {
      return haystack.indexOf(word) >= 0;
    });
  }

  // The kinds of `rows`, each once, in the order the table first shows them.
  function kinds(rows) {
    var seen = {};
    return rows.map(function (r) { return r.kind; }).filter(function (k) {
      if (Object.prototype.hasOwnProperty.call(seen, k)) { return false; }
      seen[k] = true;
      return true;
    });
  }

  function counted(shown, total) {
    var ids = total === 1 ? " id" : " ids";
    return shown === total ? total + ids : shown + " of " + total + ids;
  }

  function attachTo(doc, box) {
    var rows = Array.prototype.map.call(box.querySelectorAll("tr[data-kind]"), function (tr) {
      return { tr: tr, kind: tr.getAttribute("data-kind") || "", text: tr.textContent || "" };
    });
    var bar = element(doc, "div", "pl-plugin-filter");
    var search = element(doc, "input", "pl-plugin-search");
    search.setAttribute("type", "search");
    search.setAttribute("placeholder", "Search by id, name or detail");
    search.setAttribute("aria-label", "Search the ids");
    bar.appendChild(search);
    var kind = element(doc, "select", "pl-ids-kind");
    kind.setAttribute("aria-label", "Kind");
    var all = element(doc, "option", "", "All kinds");
    all.setAttribute("value", "");
    kind.appendChild(all);
    kinds(rows).forEach(function (k) {
      var option = element(doc, "option", "", k);
      option.setAttribute("value", k);
      kind.appendChild(option);
    });
    bar.appendChild(kind);
    var count = element(doc, "span", "pl-plugin-count");
    bar.appendChild(count);
    var none = element(doc, "p", "pl-ids-none", "No id matches.");
    function update() {
      var shown = 0;
      rows.forEach(function (r) {
        r.tr.hidden = !matches(r, search.value, kind.value);
        if (!r.tr.hidden) { shown++; }
      });
      none.hidden = shown > 0;
      count.textContent = counted(shown, rows.length);
    }
    search.addEventListener("input", update);
    kind.addEventListener("change", update);
    box.insertBefore(bar, box.children[0]);
    box.insertBefore(none, box.children[1]);
    update();
  }

  function attach(doc) {
    Array.prototype.forEach.call(doc.querySelectorAll(".pl-ids"), function (box) { attachTo(doc, box); });
  }

  return { matches: matches, kinds: kinds, counted: counted, attach: attach };
})();

if (typeof module !== "undefined" && module.exports) {
  module.exports = ProLeakIds;
} else if (typeof document$ !== "undefined") {
  // Instant navigation swaps the page without reloading the scripts.
  document$.subscribe(function () { ProLeakIds.attach(document); });
} else {
  ProLeakIds.attach(document);
}
