// The key is the one of `colorSchemeManager` in src/app/app.tsx.
(function () {
  var choice;
  try {
    choice = localStorage.getItem('letsmeet-color-scheme');
  } catch {
    // Without a storage, the setting of the computer counts.
  }
  var dark =
    choice === 'dark' || (choice !== 'light' && matchMedia('(prefers-color-scheme: dark)').matches);
  document.documentElement.setAttribute('data-mantine-color-scheme', dark ? 'dark' : 'light');
})();
