// The links to ProLeak Setup: each one marked data-pl-setup names and links the file of the
// installer's latest release for its system ("windows" or "linux"), read from GitHub as the page
// opens; one marked "auto" (the home page's button) links the file for the visitor's system.
// Without a release, or for another system, a link keeps what the page gives it.
var ProLeakSetup = (function () {
  "use strict";
  var Latest = "https://api.github.com/repos/LegionTD2-Modding/ProLeakInstaller/releases/latest";
  // The installer workflow's file names, and where GitHub serves a release's files.
  var Files = {
    windows: /^ProLeakSetup-([0-9][0-9A-Za-z.+-]*)\.exe$/,
    linux: /^ProLeakSetup-([0-9][0-9A-Za-z.+-]*)-x86_64\.AppImage$/,
  };
  var Served = /^https:\/\/github\.com\/LegionTD2-Modding\/ProLeakInstaller\/releases\/download\/[^\/?#]+\/[^\/?#]+$/;
  var Names = { windows: "Windows", linux: "Linux" };

  // Each system's file in a release (GitHub's JSON): its name, address and version; none for a
  // system the release has no file for, or a file served from anywhere else.
  function files(text) {
    var release;
    try { release = JSON.parse(text); } catch (e) { return {}; }
    var found = {};
    ((release && release.assets) || []).forEach(function (asset) {
      if (!asset || typeof asset.name !== "string" || typeof asset.browser_download_url !== "string") { return; }
      if (!Served.test(asset.browser_download_url)) { return; }
      Object.keys(Files).forEach(function (system) {
        var m = Files[system].exec(asset.name);
        if (m && !found[system]) { found[system] = { name: asset.name, url: asset.browser_download_url, version: m[1] }; }
      });
    });
    return found;
  }

  // The visitor's system as the browser tells it: "windows", "linux" (not Android) or null.
  function system(nav) {
    var platform = String((nav && nav.userAgentData && nav.userAgentData.platform) || (nav && nav.platform) || "");
    var agent = String((nav && nav.userAgent) || "");
    if (/android/i.test(platform) || /android/i.test(agent)) { return null; }
    if (/^win/i.test(platform) || /Windows/.test(agent)) { return "windows"; }
    if (/linux/i.test(platform) || /Linux|X11/.test(agent)) { return "linux"; }
    return null;
  }

  // The links on the page given the release's files: a system's link names its file; the home
  // page's names the version and the system.
  function apply(doc, found, nav) {
    var links = doc.querySelectorAll ? doc.querySelectorAll("[data-pl-setup]") : [];
    for (var i = 0; i < links.length; i++) {
      var link = links[i];
      var wanted = link.getAttribute("data-pl-setup");
      var own = wanted === "auto" ? system(nav) : wanted;
      var file = own ? found[own] : null;
      if (!file) { continue; }
      link.setAttribute("href", file.url);
      var label = link.querySelector ? link.querySelector("[data-pl-setup-label]") : null;
      if (wanted === "auto") {
        if (label) { label.textContent = "Download ProLeak " + file.version + " for " + Names[own]; }
        link.setAttribute("title", file.name);
      } else {
        (label || link).textContent = file.name;
      }
    }
  }

  function load(doc, fetch, nav) {
    if (!doc.querySelector || !doc.querySelector("[data-pl-setup]") || !fetch) { return Promise.resolve(); }
    return fetch(Latest, { headers: { Accept: "application/vnd.github+json" } })
      .then(function (r) { return r.ok ? r.text() : ""; })
      .then(function (text) { apply(doc, files(text), nav); }, function () {});
  }

  return { files: files, system: system, apply: apply, load: load };
}());

if (typeof module !== "undefined") {
  module.exports = ProLeakSetup;
} else if (typeof document$ !== "undefined") {
  // Instant navigation swaps the page without reloading the scripts.
  document$.subscribe(function () { ProLeakSetup.load(document, window.fetch && window.fetch.bind(window), navigator); });
} else {
  ProLeakSetup.load(document, window.fetch && window.fetch.bind(window), navigator);
}
