// A side menu shows its scrollbar only while what it lists runs past it by more than a few
// pixels; a menu that fits, or misses fitting by a rounding slip, shows none.
(function () {
  "use strict";
  var Slack = 8;
  var watched = new WeakSet();

  function measure(wrap) {
    wrap.classList.toggle("pl-scrolls", wrap.scrollHeight - wrap.clientHeight > Slack);
  }

  // A menu changes height as the page scrolls under the header, and its list as sections open;
  // instant navigation swaps both for new ones.
  var observer = new ResizeObserver(function (entries) {
    entries.forEach(function (entry) {
      var wrap = entry.target.closest(".md-sidebar__scrollwrap");
      if (wrap) {
        measure(wrap);
      }
    });
  });

  function watch() {
    document.querySelectorAll(".md-sidebar__scrollwrap").forEach(function (wrap) {
      if (!watched.has(wrap)) {
        watched.add(wrap);
        observer.observe(wrap);
        Array.prototype.forEach.call(wrap.children, function (list) { observer.observe(list); });
      }
      measure(wrap);
    });
  }

  new MutationObserver(watch).observe(document.body, { childList: true, subtree: true });
  watch();
}());
