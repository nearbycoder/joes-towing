mergeInto(LibraryManager.library, {
  // How many real pixels the canvas gets per CSS pixel. A 4K laptop with a tiny graphics chip does not want all of them.
  JoeDpr: function (x) { Module.devicePixelRatio = Math.min(window.devicePixelRatio || 1, x); },
  // How much of the screen the camera hole eats, left (0) and right (1), as a share of the width.
  JoeEdge: function (s) { var d = window.joeEdge; if (!d) { d = window.joeEdge = document.createElement("div"); d.style.cssText = "position:fixed;visibility:hidden;padding:0 env(safe-area-inset-right) 0 env(safe-area-inset-left)"; document.body.appendChild(d); } return parseFloat(getComputedStyle(d)[s ? "paddingRight" : "paddingLeft"]) / innerWidth || 0; },
  JoeCanFull: function () { return document.documentElement.requestFullscreen ? 1 : 0; },
  JoeFull: function () {
    if (document.fullscreenElement) { document.exitFullscreen(); return; }
    document.documentElement.requestFullscreen({ navigationUI: "hide" }).then(function () { if (screen.orientation && screen.orientation.lock) screen.orientation.lock("landscape").catch(function () {}); }).catch(function () {});
  }
});
mergeInto(LibraryManager.library, {
  // The web page keeps its posters up until the city is standing.
  JoeLoad: function (p, s) { if (window.joeLoad) window.joeLoad(p, UTF8ToString(s)); },
  JoeReady: function () {
    if (window.joeReady) window.joeReady(); if (window.joeEars) return; window.joeEars = 1;
    // Another tab, a phone call, the lock screen: stop the clock and the noise.
    var hush = function (off) { try { var c = WEBAudio.audioContext; if (c) { if (off) c.suspend(); else c.resume(); } } catch (e) {} };
    document.addEventListener("visibilitychange", function () { if (document.hidden) SendMessage("Game", "Away"); hush(document.hidden); });
    document.addEventListener("pointerlockchange", function () { if (!document.pointerLockElement) SendMessage("Game", "Unlocked"); });
  }
});
