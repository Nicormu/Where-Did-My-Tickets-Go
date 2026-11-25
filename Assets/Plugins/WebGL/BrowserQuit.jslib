mergeInto(LibraryManager.library, {
  // The page defines nimjQuit (see index.html), this just calls it.
  BrowserQuit: function () {
    if (typeof window.nimjQuit === "function") {
      window.nimjQuit();
    }
  }
});
