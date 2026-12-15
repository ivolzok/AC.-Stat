export const THEME_KEY = "acstats_theme_v1";

export function readTheme(storage) {
  try {
    return (storage ?? localStorage).getItem(THEME_KEY) === "dark" ? "dark" : "light";
  } catch {
    return "light";
  }
}

export function applyTheme(theme, persist = true) {
  const next = theme === "dark" ? "dark" : "light";
  document.documentElement.dataset.theme = next;
  if (persist) {
    try { localStorage.setItem(THEME_KEY, next); } catch { /* theme still works */ }
  }
  return next;
}
