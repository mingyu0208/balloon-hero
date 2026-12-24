mergeInto(LibraryManager.library, {
  ShowPage: function (menu) { if (window.showPage) window.showPage(menu !== 0); },
  AskNamePage: function (now, max) { if (window.askName) window.askName(UTF8ToString(now), max); }
});
