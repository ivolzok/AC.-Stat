export const normalizeSearch = value => String(value ?? '').trim().toLocaleLowerCase('ru');
export const matchesSearch = (value, query) => normalizeSearch(value).includes(normalizeSearch(query));
export function orderedChoices(items, query = '', selected = [], preserveOrder = false) {
  const active = new Set(selected.map(String));
  return items.filter(item => matchesSearch(item.label, query))
    .sort((a, b) => Number(active.has(String(b.id))) - Number(active.has(String(a.id))) || (preserveOrder ? 0 : a.label.localeCompare(b.label, 'ru', { numeric: true })));
}

