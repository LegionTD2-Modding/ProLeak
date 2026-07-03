// Ko-fi's Support button at the right end of the tabs row, under the repository link, and on
// small screens in the side menu, under the repository link there. The widget's own draw() writes
// into the page as it loads, which instant navigation never repeats: the buttons go in from the
// widget's HTML on every page instead.
(function () {
  "use strict";

  function place() {
    var grid = document.querySelector(".md-tabs .md-grid");
    if (!grid || grid.querySelector(".pl-kofi") || typeof kofiwidget2 === "undefined") { return; }
    kofiwidget2.init("Support the project", "#f39321", "I0H3297ZTK");
    var box = document.createElement("div");
    box.className = "pl-kofi";
    box.innerHTML = kofiwidget2.getHTML();
    grid.appendChild(box);
  }

  if (typeof document$ !== "undefined") { document$.subscribe(place); }
  else { document.addEventListener("DOMContentLoaded", place); }
})();
