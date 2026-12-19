mergeInto(LibraryManager.library, {
  LostDriveTouch: function () {
    return (window.matchMedia('(pointer: coarse)').matches || navigator.maxTouchPoints > 0) ? 1 : 0;
  }
});
