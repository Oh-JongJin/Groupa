(function () {
  "use strict";

  var script = document.currentScript;
  var ASSETS = script && script.src ? script.src.replace(/[^/]*$/, "") : "assets/";
  var PAGE_LANG = document.documentElement.lang === "ko" ? "ko" : "en";

  // === Download buttons ===
  // Point them straight at the newest release files. Without this (or when GitHub cannot be reached)
  // they open the release page.
  fetch("https://api.github.com/repos/Oh-JongJin/Groupa/releases/latest")
    .then(function (response) { return response.ok ? response.json() : null; })
    .then(function (release) {
      if (!release || !Array.isArray(release.assets)) return;
      document.querySelectorAll("a[data-asset]").forEach(function (link) {
        var suffix = "_" + link.getAttribute("data-asset") + ".zip";
        var asset = release.assets.find(function (a) { return a.name.endsWith(suffix); });
        if (asset) link.href = asset.browser_download_url;
      });
      if (!release.tag_name) return;
      document.querySelectorAll("[data-version]").forEach(function (version) {
        version.textContent = release.tag_name.replace(/^v/, "");
        if (version.parentElement.hidden) version.parentElement.hidden = false;
      });
    })
    .catch(function () {});

  // === Sections fade in as they are reached ===
  var reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
  if ("IntersectionObserver" in window && !reduceMotion.matches) {
    var revealer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (!entry.isIntersecting) return;
        entry.target.classList.add("in");
        revealer.unobserve(entry.target);
      });
    }, { rootMargin: "0px 0px -8% 0px" });
    document.querySelectorAll(".reveal").forEach(function (el) { revealer.observe(el); });
  } else {
    document.querySelectorAll(".reveal").forEach(function (el) { el.classList.add("in"); });
  }

  // === Demos ===
  // Drawn, not recorded: a simplified desktop and the Groupa popup, played by the small scripts below.
  // The popup follows the app's own rules (number keys, search order, group labels in results).

  var TEXT = {
    ko: {
      groupa: "Groupa", settings: "그룹 설정", prefs: "환경 설정",
      theme: "테마", light: "라이트", dark: "다크", language: "언어",
      groups: { work: "업무", dev: "개발", play: "여가" },
      apps: {
        notepad: "메모장", calc: "계산기", explorer: "파일 탐색기", mail: "메일", browser: "브라우저",
        terminal: "터미널", code: "코드 편집기", project: "프로젝트 폴더", wiki: "팀 위키",
        music: "음악", photos: "사진", chat: "메신저", calendar: "캘린더"
      },
      typing: ["ㅁ", "메", "멧", "메시", "메신"]
    },
    en: {
      groupa: "Groupa", settings: "Group Settings", prefs: "Preferences",
      theme: "Theme", light: "Light", dark: "Dark", language: "Language",
      groups: { work: "Work", dev: "Dev", play: "Fun" },
      apps: {
        notepad: "Notepad", calc: "Calculator", explorer: "File Explorer", mail: "Mail", browser: "Browser",
        terminal: "Terminal", code: "Code Editor", project: "Projects folder", wiki: "Team wiki",
        music: "Music", photos: "Photos", chat: "Messenger", calendar: "Calendar"
      },
      typing: ["c", "ca", "cal", "cale"]
    }
  };

  // Generic drawn icons: a coloured tile and a simple glyph
  var APPS = {
    notepad:  { c: "#4a90e2", d: "M7.5 4h9A1.5 1.5 0 0 1 18 5.5v13a1.5 1.5 0 0 1-1.5 1.5h-9A1.5 1.5 0 0 1 6 18.5v-13A1.5 1.5 0 0 1 7.5 4zM9 9h6M9 12h6M9 15h3.5" },
    calc:     { c: "#5b6472", d: "M7.5 4h9A1.5 1.5 0 0 1 18 5.5v13a1.5 1.5 0 0 1-1.5 1.5h-9A1.5 1.5 0 0 1 6 18.5v-13A1.5 1.5 0 0 1 7.5 4zM9 8h6M9 12h.01M12 12h.01M15 12h.01M9 16h.01M12 16h.01M15 16h.01" },
    explorer: { c: "#f2b233", d: "M4 8.5A1.5 1.5 0 0 1 5.5 7H9l2 2h7.5A1.5 1.5 0 0 1 20 10.5v6a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 16.5z" },
    mail:     { c: "#2fa8a0", d: "M5 7h14a1 1 0 0 1 1 1v8a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V8a1 1 0 0 1 1-1zM4.5 8l7.5 5.5L19.5 8" },
    browser:  { c: "#e2674a", d: "M12 4a8 8 0 1 0 0 16 8 8 0 0 0 0-16zM4 12h16M12 4c2.7 2.6 2.7 13.4 0 16M12 4c-2.7 2.6-2.7 13.4 0 16" },
    terminal: { c: "#2b3442", d: "M5 6h14a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1zM7.5 10l2.5 2-2.5 2M12.5 14.5h4" },
    code:     { c: "#3f7ee8", d: "M9 8l-4 4 4 4M15 8l4 4-4 4M13.2 6l-2.4 12" },
    project:  { c: "#e8a13a", d: "M4 8.5A1.5 1.5 0 0 1 5.5 7H9l2 2h7.5A1.5 1.5 0 0 1 20 10.5v6a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 16.5zM9 13.5h6" },
    wiki:     { c: "#7a68d8", d: "M10.5 13.5a3.5 3.5 0 0 0 5 0l2.5-2.5a3.5 3.5 0 0 0-5-5l-1 1M13.5 10.5a3.5 3.5 0 0 0-5 0L6 13a3.5 3.5 0 0 0 5 5l1-1" },
    music:    { c: "#e2557f", d: "M9 17V6.5l9-2V15M9 17a2 2 0 1 1-4 0 2 2 0 0 1 4 0zM18 15a2 2 0 1 1-4 0 2 2 0 0 1 4 0z" },
    photos:   { c: "#3aa66b", d: "M5 6h14a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1zM4.5 15.5l4-4 3.5 3.5 2.5-2.5 5 5M15.5 9.5h.01" },
    chat:     { c: "#f0b429", d: "M6 6h12a1 1 0 0 1 1 1v7a1 1 0 0 1-1 1h-7l-4 3v-3H6a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1z" },
    calendar: { c: "#d9534f", d: "M6 6h12a1 1 0 0 1 1 1v11a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1zM5 10h14M9 4v3.5M15 4v3.5" }
  };

  var GROUPS = [
    { key: "work", apps: ["notepad", "calc", "explorer", "mail", "browser"] },
    { key: "dev", apps: ["terminal", "code", "project", "wiki"] },
    { key: "play", apps: ["music", "photos", "chat", "calendar"] }
  ];

  function appIcon(key, small) {
    var app = APPS[key];
    return '<span class="ai' + (small ? " ai-s" : "") + '" style="--c:' + app.c + '">' +
      '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="' + app.d + '"/></svg></span>';
  }

  // --- The app's search rule (Helpers/SearchText.cs, PopupSearch.cs), so the results shown are the real ones ---
  var FINAL_AS_INITIAL = {
    "\u11A8": "\u1100", "\u11A9": "\u1101", "\u11AB": "\u1102", "\u11AE": "\u1103", "\u11AF": "\u1105",
    "\u11B7": "\u1106", "\u11B8": "\u1107", "\u11BA": "\u1109", "\u11BB": "\u110A", "\u11BC": "\u110B",
    "\u11BD": "\u110C", "\u11BE": "\u110E", "\u11BF": "\u110F", "\u11C0": "\u1110", "\u11C1": "\u1111",
    "\u11C2": "\u1112"
  };
  function searchKey(text) {
    return text.normalize("NFKD").replace(/[\u0300-\u036f]/g, "").toLowerCase();
  }
  function matches(text, needle, anchored) {
    var haystack = searchKey(text);
    var key = searchKey(needle);
    var keys = [key];
    var moved = FINAL_AS_INITIAL[key.charAt(key.length - 1)];
    if (moved) keys.push(key.slice(0, -1) + moved);
    return keys.some(function (k) {
      return k.length > 0 && (anchored ? haystack.indexOf(k) === 0 : haystack.indexOf(k) >= 0);
    });
  }
  /** Names that start with the text first, then names that contain it; the current group before the others. */
  function findApps(query, currentGroup, lang) {
    var starting = [], containing = [];
    var order = [currentGroup].concat(GROUPS.map(function (_, i) { return i; }).filter(function (i) { return i !== currentGroup; }));
    order.forEach(function (index) {
      GROUPS[index].apps.forEach(function (key) {
        var name = TEXT[lang].apps[key];
        var item = { key: key, label: index === currentGroup ? "" : TEXT[lang].groups[GROUPS[index].key] };
        if (matches(name, query, true)) starting.push(item);
        else if (matches(name, query, false)) containing.push(item);
      });
    });
    return starting.concat(containing);
  }

  // --- Building blocks ---
  var ICON_LIST = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 7h10M9 12h10M9 17h10M5 7h.01M5 12h.01M5 17h.01"/></svg>';
  var ICON_GEAR = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6zM12 3.5l1.2 2.3 2.5-.6.9 2.4 2.5.7-.6 2.5 1.9 1.7-1.9 1.7.6 2.5-2.5.7-.9 2.4-2.5-.6L12 21l-1.2-2.3-2.5.6-.9-2.4-2.5-.7.6-2.5L3.6 12l1.9-1.7-.6-2.5 2.5-.7.9-2.4 2.5.6z"/></svg>';
  var ICON_SEARCH = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M10.5 5a5.5 5.5 0 1 0 0 11 5.5 5.5 0 0 0 0-11zM15 15l4.5 4.5"/></svg>';
  var CURSOR = '<svg class="cursor" viewBox="0 0 24 24" aria-hidden="true"><path d="M5 3l14 8.5-6.2 1.3 3.4 6.4-2.6 1.4-3.4-6.5L6 18.5z"/></svg>';

  function rowsHtml(items, lang, searching) {
    return items.map(function (item, i) {
      var key = item.key || item;
      var trailing = searching
        ? (item.label ? '<span class="gp-label">' + item.label + "</span>" : "")
        : (i < 9 ? '<span class="gp-num">' + (i + 1) + "</span>" : "");
      return '<li class="gp-row" data-app="' + key + '">' + appIcon(key) +
        '<span class="gp-name">' + TEXT[lang].apps[key] + "</span>" + trailing + "</li>";
    }).join("");
  }

  function popupHtml(options) {
    var lang = options.lang, text = TEXT[lang];
    var top = options.tabs
      ? '<div class="gp-tabs">' + GROUPS.map(function (g, i) {
          return '<span class="gp-tab' + (i === options.group ? " on" : "") + '">' + text.groups[g.key] + "</span>";
        }).join("") + "</div>"
      : '<div class="gp-head">' + text.groupa + "</div>";
    return '<div class="gp' + (options.open ? " open" : "") + '" data-theme="' + options.theme + '">' + top +
      '<div class="gp-search">' + ICON_SEARCH + '<span class="gp-query"></span><span class="gp-caret"></span></div>' +
      '<div class="gp-sep"></div>' +
      '<ul class="gp-list">' + rowsHtml(GROUPS[options.group].apps, lang, false) + "</ul>" +
      '<div class="gp-sep"></div>' +
      '<div class="gp-foot"><span>' + ICON_LIST + '<b class="gp-settings">' + text.settings + "</b></span>" +
      "<span>" + ICON_GEAR + '<b class="gp-prefs">' + text.prefs + "</b></span></div></div>";
  }

  function pageTheme() {
    return window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
  }

  /**
   * A stage: wallpaper, an app window, the popup, the taskbar, key caps and a mouse pointer.
   * Laid out at a fixed size (options.w × options.h) and scaled to its container.
   */
  function buildStage(root, options) {
    var theme = options.theme || pageTheme();
    var taskbar = options.taskbar === false ? "" :
      '<div class="tb"><i class="tb-start"></i><i class="tb-find"></i><i class="tb-app a"></i><i class="tb-app b"></i>' +
      '<i class="tb-app c"></i><span class="tb-groupa"><img src="' + ASSETS + 'icon-64.png" alt="" width="26" height="26"></span></div>';
    root.innerHTML =
      '<div class="stage' + (taskbar ? "" : " no-tb") + '" data-theme="' + theme + '" style="width:' + options.w + "px;height:" + options.h + 'px">' +
      (options.extra || "") +
      '<div class="win"><div class="win-bar"><span class="win-ico"></span><b class="win-title"></b><i></i><i></i><i></i></div>' +
      '<div class="win-body"><u></u><u></u><u></u><u></u><u></u></div></div>' +
      popupHtml({ lang: options.lang || PAGE_LANG, theme: theme, tabs: !!options.tabs, group: options.group || 0, open: !!options.open }) +
      taskbar + '<div class="keys"></div>' + (options.cursor ? CURSOR : "") + "</div>";

    var stage = root.firstChild;
    var refs = {
      root: root, stage: stage, options: options, lang: options.lang || PAGE_LANG, group: options.group || 0,
      gp: stage.querySelector(".gp"), list: stage.querySelector(".gp-list"),
      win: stage.querySelector(".win"), keys: stage.querySelector(".keys"),
      cursor: stage.querySelector(".cursor"), groupa: stage.querySelector(".tb-groupa")
    };
    fit(refs);

    // The popup sits above Groupa's taskbar button (or in the middle of a stage without a taskbar)
    var centre = refs.groupa ? place(refs, refs.groupa).x + refs.groupa.offsetWidth / 2 : (options.popupCentre || options.w / 2);
    var left = Math.max(12, Math.min(options.w - refs.gp.offsetWidth - 12, centre - refs.gp.offsetWidth / 2));
    refs.gp.style.left = left + "px";
    // Key caps go beside the popup, not over it
    if (refs.groupa) refs.keys.style.width = left + "px";
    if (options.open && refs.groupa) refs.groupa.classList.add("on");
    return refs;
  }

  function fit(refs) {
    var scale = refs.root.clientWidth / refs.options.w;
    refs.stage.style.transform = "scale(" + scale + ")";
  }

  /** Top-left corner of an element inside the stage, in the stage's own (unscaled) pixels. */
  function place(refs, el) {
    var x = 0, y = 0;
    while (el && el !== refs.stage) {
      x += el.offsetLeft;
      y += el.offsetTop;
      el = el.offsetParent;
    }
    return { x: x, y: y };
  }

  function rows(refs) { return refs.list.querySelectorAll(".gp-row"); }

  function openPopup(refs, open) {
    refs.gp.classList.toggle("open", open);
    if (refs.groupa) refs.groupa.classList.toggle("on", open);
  }

  function openWindow(refs, key) {
    if (!key) { refs.win.classList.remove("open"); return; }
    refs.win.querySelector(".win-ico").innerHTML = appIcon(key, true);
    refs.win.querySelector(".win-title").textContent = TEXT[refs.lang].apps[key];
    refs.win.style.setProperty("--c", APPS[key].c);
    refs.win.classList.add("open");
  }

  function showKeys(refs, caps) {
    if (!caps) { refs.keys.classList.remove("show", "down"); return; }
    refs.keys.innerHTML = caps.map(function (cap) { return "<kbd>" + cap + "</kbd>"; }).join("<em>+</em>");
    refs.keys.classList.remove("down");
    refs.keys.classList.add("show");
  }

  function pointAt(refs, el, fx, fy) {
    var p = place(refs, el);
    moveCursor(refs, p.x + el.offsetWidth * (fx == null ? 0.5 : fx), p.y + el.offsetHeight * (fy == null ? 0.5 : fy));
  }
  function moveCursor(refs, x, y, instantly) {
    if (instantly) refs.cursor.style.transition = "none";
    refs.cursor.style.transform = "translate(" + x + "px," + y + "px)";
    if (instantly) { void refs.cursor.offsetWidth; refs.cursor.style.transition = ""; }
  }

  function setSearch(refs, query, currentGroup) {
    var searching = query.length > 0;
    refs.gp.classList.toggle("searching", searching);
    refs.gp.querySelector(".gp-query").textContent = query;
    var items = searching ? findApps(query, currentGroup, refs.lang) : GROUPS[currentGroup].apps;
    refs.list.innerHTML = rowsHtml(items, refs.lang, searching);
    if (searching && items.length) rows(refs)[0].classList.add("sel");
    return items;
  }

  function showGroup(refs, index, direction) {
    refs.group = index;
    refs.gp.querySelectorAll(".gp-tab").forEach(function (tab, i) { tab.classList.toggle("on", i === index); });
    refs.list.innerHTML = rowsHtml(GROUPS[index].apps, refs.lang, false);
    refs.list.classList.remove("from-left", "from-right");
    void refs.list.offsetWidth;
    refs.list.classList.add(direction < 0 ? "from-left" : "from-right");
    rows(refs)[0].classList.add("sel"); // switching groups from the keyboard highlights the first app
  }

  // --- Scenes ---
  // setup(root, poster) builds the stage (poster: the still picture shown without motion);
  // play(refs, step) runs once through; the player repeats it while the demo is on screen.

  var launchRound = 0;
  var SCENES = {
    // Hero: click the taskbar button, the popup pops up, click an app, it opens
    launch: {
      setup: function (root, poster) {
        var refs = buildStage(root, { w: 640, h: 430, cursor: true, open: poster });
        if (poster) { rows(refs)[1].classList.add("hover"); pointAt(refs, rows(refs)[1], 0.62, 0.6); }
        else moveCursor(refs, 470, 150, true);
        return refs;
      },
      play: async function (refs, step) {
        var index = [1, 3, 0][launchRound++ % 3];
        await step(700);
        pointAt(refs, refs.groupa, 0.5, 0.55);
        await step(750);
        await click(refs, step);
        openPopup(refs, true);
        await step(800);
        var row = rows(refs)[index];
        pointAt(refs, row, 0.62, 0.6);
        await step(420);
        row.classList.add("hover");
        await step(450);
        await click(refs, step);
        row.classList.add("hit");
        await step(170);
        openPopup(refs, false);
        await step(200);
        openWindow(refs, row.getAttribute("data-app"));
        moveCursor(refs, 470, 150);
        await step(1900);
        openWindow(refs, null);
        await step(650);
      }
    },

    // Hotkey from anywhere, then a number key
    keys: {
      setup: function (root, poster) {
        var refs = buildStage(root, { w: 520, h: 400, open: poster });
        if (poster) { showKeys(refs, ["3"]); rows(refs)[2].classList.add("sel"); }
        return refs;
      },
      play: async function (refs, step) {
        var index = [2, 0, 4][launchRound++ % 3];
        await step(600);
        showKeys(refs, ["Ctrl", "Shift", "G"]);
        await step(380);
        refs.keys.classList.add("down");
        await step(140);
        openPopup(refs, true);
        await step(900);
        showKeys(refs, null);
        await step(350);
        showKeys(refs, [String(index + 1)]);
        await step(380);
        refs.keys.classList.add("down");
        rows(refs)[index].classList.add("sel", "hit");
        await step(330);
        openPopup(refs, false);
        showKeys(refs, null);
        await step(200);
        openWindow(refs, rows(refs)[index].getAttribute("data-app"));
        await step(1700);
        openWindow(refs, null);
        await step(600);
      }
    },

    // Type: every group is searched, results from other groups carry the group's name
    search: {
      setup: function (root, poster) {
        var refs = buildStage(root, { w: 520, h: 400, tabs: true, open: true });
        if (poster) setSearch(refs, TEXT[refs.lang].typing[1], 0);
        return refs;
      },
      play: async function (refs, step) {
        var frames = TEXT[refs.lang].typing;
        var items = [];
        await step(900);
        for (var i = 0; i < frames.length; i++) {
          items = setSearch(refs, frames[i], 0);
          await step(i === 1 ? 900 : 360);
        }
        await step(500);
        showKeys(refs, ["Enter"]);
        await step(380);
        refs.keys.classList.add("down");
        rows(refs)[0].classList.add("hit");
        await step(300);
        openPopup(refs, false);
        showKeys(refs, null);
        await step(200);
        openWindow(refs, items[0].key);
        await step(1700);
        openWindow(refs, null);
        await step(500);
        setSearch(refs, "", 0);
        openPopup(refs, true);
        await step(500);
      }
    },

    // Groups: tabs, switched with the arrow keys
    groups: {
      setup: function (root) {
        return buildStage(root, { w: 520, h: 400, tabs: true, open: true });
      },
      play: async function (refs, step) {
        var moves = [1, 1, -1, -1];
        await step(1000);
        for (var i = 0; i < moves.length; i++) {
          showKeys(refs, [moves[i] > 0 ? "→" : "←"]);
          await step(360);
          refs.keys.classList.add("down");
          showGroup(refs, refs.group + moves[i], moves[i]);
          await step(420);
          showKeys(refs, null);
          await step(1000);
        }
      }
    },

    // Preferences: dark / light, Korean / English
    theme: {
      setup: function (root) {
        var text = TEXT[PAGE_LANG];
        var other = PAGE_LANG === "ko" ? "English" : "한국어";
        var own = PAGE_LANG === "ko" ? "한국어" : "English";
        var refs = buildStage(root, {
          w: 520, h: 400, taskbar: false, cursor: true, open: true, theme: "light", popupCentre: 368,
          extra: '<div class="prefs"><div><span>' + text.theme + '</span><p class="seg" data-seg="theme"><b class="on">' + text.light +
            "</b><b>" + text.dark + '</b></p></div><div><span>' + text.language + '</span><p class="seg" data-seg="lang"><b class="on">' +
            own + "</b><b>" + other + "</b></p></div></div>"
        });
        moveCursor(refs, 150, 300, true);
        return refs;
      },
      play: async function (refs, step) {
        var otherLang = PAGE_LANG === "ko" ? "en" : "ko";
        var themeSeg = refs.stage.querySelectorAll('[data-seg="theme"] b');
        var langSeg = refs.stage.querySelectorAll('[data-seg="lang"] b');
        var moves = [
          [themeSeg, 1, function () { setTheme(refs, "dark"); }],
          [langSeg, 1, function () { setLanguage(refs, otherLang); }],
          [themeSeg, 0, function () { setTheme(refs, "light"); }],
          [langSeg, 0, function () { setLanguage(refs, PAGE_LANG); }]
        ];
        await step(900);
        for (var i = 0; i < moves.length; i++) {
          var seg = moves[i][0], on = moves[i][1];
          pointAt(refs, seg[on], 0.5, 0.6);
          await step(700);
          await click(refs, step);
          seg[on].classList.add("on");
          seg[1 - on].classList.remove("on");
          moves[i][2]();
          await step(1300);
        }
      }
    }
  };

  function setTheme(refs, theme) {
    refs.stage.setAttribute("data-theme", theme);
    refs.gp.setAttribute("data-theme", theme);
  }
  function setLanguage(refs, lang) {
    refs.lang = lang;
    refs.gp.querySelectorAll(".gp-tab").forEach(function (tab, i) { tab.textContent = TEXT[lang].groups[GROUPS[i].key]; });
    var head = refs.gp.querySelector(".gp-head");
    if (head) head.textContent = TEXT[lang].groupa;
    refs.gp.querySelector(".gp-settings").textContent = TEXT[lang].settings;
    refs.gp.querySelector(".gp-prefs").textContent = TEXT[lang].prefs;
    refs.list.innerHTML = rowsHtml(GROUPS[refs.group].apps, lang, false);
  }

  async function click(refs, step) {
    refs.cursor.classList.add("down");
    await step(130);
    refs.cursor.classList.remove("down");
  }

  // --- Player ---
  var STOPPED = {};
  function Player(root) {
    var scene = SCENES[root.getAttribute("data-demo")];
    if (!scene) return;
    var token = null;
    var refs = scene.setup(root, true); // the still picture, until the demo is reached

    if ("ResizeObserver" in window) new ResizeObserver(function () { if (refs) fit(refs); }).observe(root);
    else window.addEventListener("resize", function () { if (refs) fit(refs); });

    async function run() {
      var mine = token = {};
      function step(ms) {
        return new Promise(function (resolve, reject) {
          setTimeout(function () { if (token === mine) resolve(); else reject(STOPPED); }, ms);
        });
      }
      try {
        while (token === mine) {
          refs = scene.setup(root, false);
          await scene.play(refs, step);
        }
      } catch (error) {
        if (error !== STOPPED) throw error;
      }
    }
    function stop() { token = null; }

    function update(visible) {
      if (reduceMotion.matches || document.hidden) visible = false;
      if (visible && !token) run();
      else if (!visible && token) stop();
    }

    var onScreen = false;
    if ("IntersectionObserver" in window) {
      new IntersectionObserver(function (entries) {
        onScreen = entries[entries.length - 1].isIntersecting;
        update(onScreen);
      }, { threshold: 0.35 }).observe(root);
    } else {
      onScreen = true;
      update(true);
    }
    document.addEventListener("visibilitychange", function () { update(onScreen); });
    var again = function () { stop(); refs = scene.setup(root, true); update(onScreen); };
    if (reduceMotion.addEventListener) reduceMotion.addEventListener("change", again);
  }

  document.querySelectorAll("[data-demo]").forEach(function (root) { Player(root); });
})();
