// The plugins page lists the ProLeak registry as the Browse tab of the Mods menu does, read
// when the page opens: the authority file names the registry, the registry lists each plugin's
// id, repository, description and approved versions, and each plugin.yml at the latest approved
// commit gives its name and author.
// The registry is refused whole on the same faults ProLeak refuses it on.
var ProLeakPluginList = (function () {
  "use strict";
  var AuthoritySchema = "1";
  var RegistrySchema = "2";
  // PluginManifest.IdPattern and Registry.RepoPattern.
  var IdPattern = /^[a-z0-9]+([.-][a-z0-9]+)*$/;
  var RepoPattern = /^[A-Za-z0-9-]+\/[A-Za-z0-9._-]+$/;
  // Registry.CommitPattern.
  var CommitPattern = /^[0-9a-f]{40}$/;
  // PluginManifest.IconPattern: a picture inside the plugin's folder.
  var IconPattern = /^(?!.*(^|\/)\.\.?(\/|$))[A-Za-z0-9_][A-Za-z0-9_.\/-]*\.(png|jpg|jpeg)$/i;

  function object(text, what, schema) {
    var root;
    try {
      root = JSON.parse(text);
    } catch (e) {
      throw new Error(what + ": not valid JSON");
    }
    if (!root || typeof root !== "object" || Array.isArray(root)) { throw new Error(what + ": expected a JSON object"); }
    if (String(root.schema) !== schema) { throw new Error(what + ": unknown schema '" + (root.schema === undefined ? "missing" : root.schema) + "'"); }
    return root;
  }

  // The registry URL the authority file names (https only).
  function registryUrl(text) {
    var url = object(text, "authority", AuthoritySchema).registry;
    if (typeof url !== "string" || url.length === 0) { throw new Error("authority: no registry URL"); }
    if (url.indexOf("https://") !== 0) { throw new Error("authority: registry URL must be https: " + url); }
    return url;
  }

  function validRepo(repo) {
    return RepoPattern.test(repo) && !/\/\.\.?$/.test(repo);
  }

  // Every entry, in the registry's order: { id, repo, description, version, commit } with the
  // latest approved version and its commit.
  function entries(text) {
    var root = object(text, "registry", RegistrySchema);
    if (!Array.isArray(root.plugins)) { throw new Error("registry: no plugins list"); }
    var ids = {};
    var repos = {};
    return root.plugins.map(function (e) {
      if (!e || typeof e !== "object" || Array.isArray(e)) { throw new Error("registry: each plugin must be an object"); }
      var id = typeof e.id === "string" ? e.id : "";
      var repo = typeof e.repo === "string" ? e.repo : "";
      if (!IdPattern.test(id)) { throw new Error("registry: bad id '" + id + "'"); }
      if (!validRepo(repo)) { throw new Error("registry: " + id + ": bad repo '" + repo + "' (expected owner/name)"); }
      if (ids[id]) { throw new Error("registry: id " + id + " listed twice"); }
      if (repos[repo.toLowerCase()]) { throw new Error("registry: repo " + repo + " listed twice"); }
      if (!Array.isArray(e.versions) || e.versions.length === 0) { throw new Error("registry: " + id + ": no versions"); }
      var latest = e.versions[e.versions.length - 1] || {};
      var commit = typeof latest.commit === "string" ? latest.commit : "";
      if (!CommitPattern.test(commit)) { throw new Error("registry: " + id + ": bad commit '" + commit + "'"); }
      ids[id] = true;
      repos[repo.toLowerCase()] = true;
      return { id: id, repo: repo, description: typeof e.description === "string" ? e.description : "",
        version: String(latest.version || ""), commit: commit };
    });
  }

  // The top-level scalars of a plugin.yml (name, author, description, icon); nested keys are skipped.
  function manifest(text) {
    var found = {};
    String(text || "").split(/\r?\n/).forEach(function (line) {
      var m = /^([a-z]+):[ \t]*(.*?)[ \t]*$/.exec(line);
      if (!m || m[2].length === 0) { return; }
      var value = m[2];
      var quoted = /^(["'])(.*)\1$/.exec(value);
      if (quoted) {
        value = quoted[2];
      } else {
        value = value.replace(/[ \t]+#.*$/, "");
      }
      found[m[1]] = value;
    });
    return found;
  }

  // What a card shows: the manifest's name, author and icon when it has them, else the id, the
  // owner and ProLeak's helmet (the URL in `helmet`).
  function card(entry, man, helmet) {
    var owner = entry.repo.split("/")[0];
    man = man || {};
    return {
      id: entry.id,
      name: man.name || entry.id,
      author: man.author || owner,
      description: entry.description || man.description || "",
      source: "https://github.com/" + entry.repo,
      repo: entry.repo,
      icon: man.icon && IconPattern.test(man.icon) ? rawUrl(entry.repo, entry.commit, man.icon) : helmet,
    };
  }

  function rawUrl(repo, commit, path) {
    return "https://raw.githubusercontent.com/" + repo + "/" + commit + "/" + path;
  }

  function element(doc, tag, className, text) {
    var e = doc.createElement(tag);
    if (className) { e.className = className; }
    if (text !== undefined) { e.textContent = text; }
    return e;
  }

  // Whether a card stays in the list: every word of `query` is in its name, id or description
  // (case ignored), and `author` is empty or its author.
  function matches(c, query, author) {
    if (author && c.author !== author) { return false; }
    var haystack = (c.name + "\n" + c.id + "\n" + c.description).toLowerCase();
    return String(query || "").toLowerCase().split(/\s+/).every(function (word) {
      return haystack.indexOf(word) >= 0;
    });
  }

  function byText(a, b) {
    var x = a.toLowerCase();
    var y = b.toLowerCase();
    return x < y ? -1 : (x > y ? 1 : (a < b ? -1 : (a > b ? 1 : 0)));
  }

  // The authors of `cards`, each once, in alphabetical order.
  function authors(cards) {
    var seen = {};
    return cards.map(function (c) { return c.author; }).filter(function (a) {
      if (Object.prototype.hasOwnProperty.call(seen, a)) { return false; }
      seen[a] = true;
      return true;
    }).sort(byText);
  }

  function counted(shown, total) {
    var plugins = total === 1 ? " plugin" : " plugins";
    return shown === total ? total + plugins : shown + " of " + total + plugins;
  }

  function filterBar(doc, cards) {
    var bar = element(doc, "div", "pl-plugin-filter");
    var search = element(doc, "input", "pl-plugin-search");
    search.setAttribute("type", "search");
    search.setAttribute("placeholder", "Search by name, id or description");
    search.setAttribute("aria-label", "Search the plugins");
    bar.appendChild(search);
    var author = element(doc, "select", "pl-plugin-author");
    author.setAttribute("aria-label", "Author");
    var all = element(doc, "option", "", "All authors");
    all.setAttribute("value", "");
    author.appendChild(all);
    authors(cards).forEach(function (a) {
      var option = element(doc, "option", "", a);
      option.setAttribute("value", a);
      author.appendChild(option);
    });
    bar.appendChild(author);
    var count = element(doc, "span", "pl-plugin-count");
    bar.appendChild(count);
    return { bar: bar, search: search, author: author, count: count };
  }

  function item(doc, c) {
    var li = element(doc, "li", "pl-plugin");
    var icon = element(doc, "img", "pl-plugin-icon");
    icon.setAttribute("src", c.icon);
    icon.setAttribute("alt", "");
    icon.setAttribute("loading", "lazy");
    li.appendChild(icon);
    var title = element(doc, "p", "pl-plugin-title");
    title.appendChild(element(doc, "strong", "", c.name));
    title.appendChild(doc.createTextNode(" by " + c.author));
    li.appendChild(title);
    li.appendChild(element(doc, "p", "pl-plugin-id", c.id));
    if (c.description) { li.appendChild(element(doc, "p", "", c.description)); }
    var link = element(doc, "a", "", c.repo);
    link.setAttribute("href", c.source);
    var source = element(doc, "p", "pl-plugin-source", "Source: ");
    source.appendChild(link);
    li.appendChild(source);
    return li;
  }

  // The cards in alphabetical order under a search box and an author list, which hide the cards
  // that do not match as the reader types or picks.
  function render(doc, box, cards) {
    box.textContent = "";
    if (cards.length === 0) {
      box.appendChild(element(doc, "p", "", "The registry lists no plugins yet."));
      return;
    }
    cards = cards.slice().sort(function (a, b) { return byText(a.name, b.name) || byText(a.id, b.id); });
    var filter = filterBar(doc, cards);
    box.appendChild(filter.bar);
    var grid = element(doc, "div", "grid cards");
    var list = element(doc, "ul");
    var items = cards.map(function (c) { return list.appendChild(item(doc, c)); });
    grid.appendChild(list);
    box.appendChild(grid);
    var none = element(doc, "p", "pl-plugin-none", "No plugin matches.");
    box.appendChild(none);
    function apply() {
      var shown = 0;
      cards.forEach(function (c, i) {
        var keep = matches(c, filter.search.value, filter.author.value);
        items[i].hidden = !keep;
        if (keep) { shown += 1; }
      });
      filter.count.textContent = counted(shown, cards.length);
      none.hidden = shown !== 0;
    }
    filter.search.addEventListener("input", apply);
    filter.author.addEventListener("change", apply);
    apply();
  }

  function fail(doc, box, error) {
    box.textContent = "";
    box.appendChild(element(doc, "p", "", "The plugin list could not be read (" + error.message + ")."));
  }

  function text(fetcher, url) {
    return fetcher(url, { cache: "no-cache" }).then(function (r) {
      if (!r.ok) { throw new Error(url + " answered " + r.status); }
      return r.text();
    });
  }

  // Fills each list on the page; a plugin.yml that cannot be read leaves its card to the registry.
  function load(doc, fetcher) {
    var boxes = doc.querySelectorAll(".pl-plugins[data-authority]");
    return Promise.all(Array.prototype.map.call(boxes, function (box) {
      var helmet = box.getAttribute("data-helmet") || "";
      return text(fetcher, box.getAttribute("data-authority"))
        .then(function (authority) { return text(fetcher, registryUrl(authority)); })
        .then(function (registry) {
          return Promise.all(entries(registry).map(function (e) {
            return text(fetcher, rawUrl(e.repo, e.commit, "plugin.yml"))
              .then(function (yml) { return card(e, manifest(yml), helmet); }, function () { return card(e, null, helmet); });
          }));
        })
        .then(function (cards) { render(doc, box, cards); }, function (error) { fail(doc, box, error); });
    }));
  }

  return { registryUrl: registryUrl, entries: entries, manifest: manifest, card: card, matches: matches, authors: authors,
    load: load };
}());

if (typeof module !== "undefined") {
  module.exports = ProLeakPluginList;
} else if (typeof document$ !== "undefined") {
  // Instant navigation swaps the page without reloading the scripts.
  document$.subscribe(function () { ProLeakPluginList.load(document, window.fetch.bind(window)); });
} else {
  ProLeakPluginList.load(document, window.fetch.bind(window));
}
