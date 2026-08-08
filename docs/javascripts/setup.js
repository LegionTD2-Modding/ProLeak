// The home page's download button: a release build gives it each system's ProLeak Setup file
// (data-pl-windows, data-pl-linux) and the version (data-pl-version); as the page opens it shows
// the visitor's system's icon (data-pl-os), links that system's file and names the system.
// Without a file for it, the button keeps its link and words; on another system, its icon too.
var ProLeakSetup = (function () {
  "use strict";
  var Served = /^https:\/\/github\.com\/LegionTD2-Modding\/ProLeakInstaller\/releases\/latest\/download\/(ProLeakSetup\.exe|ProLeakSetup-x86_64\.AppImage)$/;
  var Names = { windows: "Windows", linux: "Linux" };

  // The visitor's system as the browser tells it: "windows", "linux" (not Android) or null.
  function system(nav) {
    var platform = String((nav && nav.userAgentData && nav.userAgentData.platform) || (nav && nav.platform) || "");
    var agent = String((nav && nav.userAgent) || "");
    if (/android/i.test(platform) || /android/i.test(agent)) { return null; }
    if (/^win/i.test(platform) || /Windows/.test(agent)) { return "windows"; }
    if (/linux/i.test(platform) || /Linux|X11/.test(agent)) { return "linux"; }
    return null;
  }

  function apply(doc, nav) {
    var links = doc.querySelectorAll ? doc.querySelectorAll('[data-pl-setup="auto"]') : [];
    var own = system(nav);
    for (var i = 0; i < links.length; i++) {
      var link = links[i];
      if (own) { link.setAttribute("data-pl-os", own); }
      var url = own ? link.getAttribute("data-pl-" + own) : null;
      if (!url || !Served.test(url)) { continue; }
      link.setAttribute("href", url);
      link.setAttribute("title", url.slice(url.lastIndexOf("/") + 1));
      var version = link.getAttribute("data-pl-version");
      var label = link.querySelector ? link.querySelector("[data-pl-setup-label]") : null;
      if (label) { label.textContent = "Download ProLeak " + (version ? version + " " : "") + "for " + Names[own]; }
    }
  }

  return { system: system, apply: apply };
}());

if (typeof module !== "undefined") {
  module.exports = ProLeakSetup;
} else if (typeof document$ !== "undefined") {
  // Instant navigation swaps the page without reloading the scripts.
  document$.subscribe(function () { ProLeakSetup.apply(document, navigator); });
} else {
  ProLeakSetup.apply(document, navigator);
}
