// Pacote alpha 0.2 (Task 10): save do navegador no localStorage. O persistentDataPath do WebGL (IndexedDB) muda
// a cada build nova no itch e o progresso sumia; o localStorage é da origem do site e fica entre builds.
mergeInto(LibraryManager.library, {
  HS_Get: function (key) {
    var value = null;
    try { value = window.localStorage.getItem(UTF8ToString(key)); } catch (e) { }
    if (value === null) return null;
    var size = lengthBytesUTF8(value) + 1;
    var buffer = _malloc(size);
    stringToUTF8(value, buffer, size);
    return buffer;
  },
  HS_Set: function (key, value) {
    try { window.localStorage.setItem(UTF8ToString(key), UTF8ToString(value)); } catch (e) { }
  },
  HS_Delete: function (key) {
    try { window.localStorage.removeItem(UTF8ToString(key)); } catch (e) { }
  }
});
