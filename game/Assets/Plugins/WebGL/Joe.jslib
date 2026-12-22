mergeInto(LibraryManager.library, {
  // How many real pixels the canvas gets per CSS pixel. A 4K laptop with a tiny graphics chip does not want all of them.
  JoeDpr: function (x) { Module.devicePixelRatio = Math.min(window.devicePixelRatio || 1, x); }
});
mergeInto(LibraryManager.library, {
  // The web page keeps its posters up until the city is standing.
  JoeLoad: function (p, s) { if (window.joeLoad) window.joeLoad(p, UTF8ToString(s)); },
  JoeReady: function () { if (window.joeReady) window.joeReady(); }
});
