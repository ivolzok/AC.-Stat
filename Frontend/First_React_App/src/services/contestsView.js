export function formatDateTime(value) {
  if (!value) return '—';
  const date = new Date(value);
  if (!Number.isFinite(date.getTime())) return '—';
  return new Intl.DateTimeFormat('ru-RU', { dateStyle: 'medium', timeStyle: 'short' }).format(date);
}
export function contestPhase(contest, now = Date.now()) {
  const start = Date.parse(contest.startsAt), end = Date.parse(contest.endsAt);
  if (!Number.isFinite(start) || !Number.isFinite(end)) return 'Даты не указаны';
  return now < start ? 'Запланирован' : now >= end ? 'Завершён' : 'Идёт';
}
export function toLocalInput(value) {
  if (!value) return '';
  const date = new Date(value);
  if (!Number.isFinite(date.getTime())) return '';
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

export function durationMinutes(start, end) {
  const ms = Date.parse(end) - Date.parse(start);
  return Number.isFinite(ms) && ms > 0 ? ms / 60000 : '';
}
export function endFromDuration(start, minutes) {
  const value = Number(minutes), time = Date.parse(start);
  if (!String(minutes).trim() || !Number.isFinite(time) || !Number.isSafeInteger(value) || value <= 0) return '';
  return toLocalInput(new Date(time + value * 60000));
}
export function countdown(contest, now = Date.now()) {
  const phase = contestPhase(contest, now);
  if (phase !== 'Идёт' && phase !== 'Запланирован') return '';
  let seconds = Math.max(0, Math.ceil((Date.parse(phase === 'Идёт' ? contest.endsAt : contest.startsAt) - now) / 1000));
  const days = Math.floor(seconds / 86400); seconds %= 86400;
  const hours = Math.floor(seconds / 3600); seconds %= 3600;
  const mins = Math.floor(seconds / 60); seconds %= 60;
  return `${phase === 'Идёт' ? 'До конца' : 'До начала'}: ${days ? `${days} д. ` : ''}${[hours, mins, seconds].map(n => String(n).padStart(2, '0')).join(':')}`;
}
export function upcomingContests(items, now = Date.now()) {
  return items.filter(c => ['Идёт', 'Запланирован'].includes(contestPhase(c, now))).sort((a,b) => {
    const activeA = contestPhase(a, now) === 'Идёт', activeB = contestPhase(b, now) === 'Идёт';
    return Number(activeB) - Number(activeA) || Date.parse(activeA ? a.endsAt : a.startsAt) - Date.parse(activeB ? b.endsAt : b.startsAt);
  });
}
