mergeInto(LibraryManager.library, {
  ShowPage: function (menu) { if (window.showPage) window.showPage(menu !== 0); }
});
