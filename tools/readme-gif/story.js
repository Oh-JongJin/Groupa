// The README demo: one storyboard on one stage, driven by a manual clock so every frame is exact.
(function () {
  "use strict";
  var G = window.__G;
  var now = 0, timers = [], finished = false;

  function step(ms) {
    return new Promise(function (resolve) { timers.push({ at: now + ms, resolve: resolve }); });
  }

  // CSS transitions and animations are paused and moved by hand, one frame at a time
  var seen = new Map();
  function moveAnimations(dt) {
    document.getAnimations().forEach(function (a) {
      if (!seen.has(a)) { a.pause(); a.currentTime = 0; seen.set(a, 0); return; }
      var t = seen.get(a) + dt;
      var end = a.effect.getComputedTiming().endTime;
      if (t >= end) { seen.delete(a); a.finish(); }
      else { a.currentTime = t; seen.set(a, t); }
    });
  }

  window.__advance = async function (dt) {
    now += dt;
    for (;;) {
      var due = timers.filter(function (t) { return t.at <= now + 0.001; });
      if (!due.length) break;
      timers = timers.filter(function (t) { return t.at > now + 0.001; });
      due.sort(function (a, b) { return a.at - b.at; }).forEach(function (t) { t.resolve(); });
      await new Promise(function (r) { setTimeout(r, 0); });
    }
    moveAnimations(dt);
    await new Promise(function (r) { requestAnimationFrame(function () { requestAnimationFrame(r); }); });
    return finished;
  };

  var root = document.getElementById("root");
  var refs = G.buildStage(root, { size: { w: 860, h: 440, narrow: false, hero: true }, tabs: true, cursor: true, theme: "light" });
  var PARK = { x: 742, y: 318 };
  G.moveCursor(refs, PARK.x, PARK.y, true);

  function reset(group) {
    G.showGroup(refs, group || 0, 0, false);
    G.setSearch(refs, "");
  }
  async function press(caps, hold, then) {
    G.showKeys(refs, caps);
    await step(360);
    refs.keys.classList.add("down");
    if (then) then();
    await step(hold);
  }
  async function hotkey() {
    G.showKeys(refs, ["Ctrl", "Shift", "G"]);
    await step(400);
    refs.keys.classList.add("down");
    await step(160);
    G.openPopup(refs, true);
    await step(760);
    G.showKeys(refs, null);
    await step(280);
  }
  async function launched(key) {
    G.openPopup(refs, false);
    G.showKeys(refs, null);
    await step(200);
    G.openWindow(refs, key);
    await step(1480);
    G.openWindow(refs, null);
    await step(280);
    reset(0);
    await step(320);
  }

  async function story() {
    // 1. Click the taskbar button, click an app
    await step(600);
    G.pointAt(refs, refs.groupa, 0.5, 0.55);
    await step(760);
    await G.click(refs, step);
    G.openPopup(refs, true);
    await step(800);
    var row = G.rows(refs)[1];
    G.pointAt(refs, row, 0.62, 0.6);
    await step(440);
    row.classList.add("hover");
    await step(440);
    await G.click(refs, step);
    row.classList.add("hit");
    await step(160);
    G.moveCursor(refs, PARK.x, PARK.y);
    await launched(row.getAttribute("data-app"));

    // 2. The hotkey, then a number key
    await hotkey();
    await press(["3"], 320, function () { G.rows(refs)[2].classList.add("sel", "hit"); });
    await launched(G.rows(refs)[2].getAttribute("data-app"));

    // 3. The hotkey, through the groups, then type a name
    await hotkey();
    for (var i = 1; i <= 2; i++) {
      await press(["\u2192"], 400, (function (g) { return function () { G.showGroup(refs, g, 1, true); }; })(i));
      G.showKeys(refs, null);
      await step(640);
    }
    var typing = G.TEXT[refs.lang].typing, items = [];
    for (var k = 0; k < typing.length; k++) {
      items = G.setSearch(refs, typing[k]);
      await step(k === 0 ? 800 : 360);
    }
    await step(440);
    await press(["Enter"], 280, function () { G.rows(refs)[0].classList.add("hit"); });
    await launched(items[0].key);
    await step(200);
    finished = true;
  }
  story();
})();
