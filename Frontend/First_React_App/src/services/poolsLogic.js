export function moveItem(ids, from, direction) {
  const nextIndex = from + direction;
  if (from < 0 || from >= ids.length || nextIndex < 0 || nextIndex >= ids.length) return [...ids];
  const next = [...ids];
  [next[from], next[nextIndex]] = [next[nextIndex], next[from]];
  return next;
}
