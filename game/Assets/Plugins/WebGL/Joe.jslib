mergeInto(LibraryManager.library, {
  // How many real pixels the canvas gets per CSS pixel. A 4K laptop with a tiny graphics chip does not want all of them.
  JoeDpr: function (x) { Module.devicePixelRatio = Math.min(window.devicePixelRatio || 1, x); }
});
