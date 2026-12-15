export const asId = (value) => String(value ?? '');
export function uniqueIds(values) {
  return [...new Set((Array.isArray(values) ? values : []).map(asId).filter(Boolean))];
}
export function readPoints(value) {
  if ((typeof value !== 'number' && typeof value !== 'string') || String(value).trim() === '') return null;
  const n = Number(value);
  return Number.isInteger(n) && n >= 1 && n <= 100 ? n : null;
}
export function validateMetadata(values) {
  const name = String(values.name ?? '').trim(), description = String(values.description ?? '').trim();
  if (!name || name.length > 100) throw new Error('Укажите название контеста (до 100 символов).');
  if (description.length > 1000) throw new Error('Описание слишком длинное (до 1000 символов).');
  const start = new Date(values.startsAt), end = new Date(values.endsAt);
  if (!values.startsAt || !values.endsAt || !Number.isFinite(+start) || !Number.isFinite(+end) || end <= start) throw new Error('Укажите корректные даты: окончание должно быть позже начала.');
  return { name, description, startsAt: start.toISOString(), endsAt: end.toISOString() };
}
export function validateContest(values, poolTaskIds) {
  const metadata = validateMetadata(values), poolId = asId(values.poolId), taskIds = uniqueIds(poolTaskIds);
  if (!poolId) throw new Error('Выберите пул задач.');
  if (!taskIds.length) throw new Error('Пул должен содержать хотя бы одну задачу.');
  if (values.taskIds && (values.taskIds.length !== taskIds.length || values.taskIds.some((id, i) => asId(id) !== taskIds[i]))) throw new Error('Контест должен содержать все задачи пула в исходном порядке.');
  const points = Object.fromEntries(taskIds.map(id => {
    const value = readPoints(values.points?.[id]);
    if (value === null) throw new Error('Укажите баллы целым числом от 1 до 100 для каждой задачи.');
    return [id, value];
  }));
  return { ...metadata, poolId, taskIds, points };
}
