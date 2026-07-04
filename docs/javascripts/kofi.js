// Ko-fi's Support button at the right end of the tabs row, under the repository link, and on
// small screens in the side menu, under the repository link there. The widget's own draw() writes
// into the page as it loads, which instant navigation never repeats: the buttons go in from the
// widget's HTML on every page instead.
(function () {
  "use strict";
  var Title = "Support ProLeak on ko-fi.com";

  function button(className) {
    var box = document.createElement("div");
    box.className = className;
    box.innerHTML = kofiwidget2.getHTML();
    var link = box.querySelector("a.kofi-button");
    if (link) { link.setAttribute("title", Title); }
    return box;
  }

  function place() {
    if (typeof kofiwidget2 === "undefined") { return; }
    kofiwidget2.init("Support the project", "#f39321", "I0H3297ZTK");
    var grid = document.querySelector(".md-tabs .md-grid");
    if (grid && !grid.querySelector(".pl-kofi")) { grid.appendChild(button("pl-kofi")); }
    var source = document.querySelector(".md-nav--primary .md-nav__source");
    if (source && !source.parentNode.querySelector(".pl-kofi-menu")) {
      source.parentNode.insertBefore(button("pl-kofi-menu"), source.nextSibling);
    }
  }

  if (typeof document$ !== "undefined") { document$.subscribe(place); }
  else { document.addEventListener("DOMContentLoaded", place); }
})();
