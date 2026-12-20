mergeInto(LibraryManager.library, {
  MKInput: function (index) {
    return window.mkInput ? window.mkInput(index) : 0;
  }
});
