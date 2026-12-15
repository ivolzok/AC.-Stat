import { fixedTags } from './systemTags.js';
function key(user, poolId) { return `acstats_pool_draft_v1:${encodeURIComponent(String(user?.id ?? user?.email ?? ''))}:${encodeURIComponent(poolId || 'new')}`; }
export function readPoolDraft(user, poolId, storage = globalThis.sessionStorage) {
  try { const data = JSON.parse(storage.getItem(key(user, poolId)) || 'null'); return data && typeof data.name === 'string' && Array.isArray(data.taskIds) ? data : null; }
  catch { return null; }
}
export function savePoolDraft(user, poolId, draft, storage = globalThis.sessionStorage) {
  try { storage.setItem(key(user, poolId), JSON.stringify(draft)); }
  catch { throw new Error('Не удалось сохранить черновик. Проверьте настройки хранения данных.'); }
}
export function clearPoolDraft(user, poolId, storage = globalThis.sessionStorage) {
  try { storage.removeItem(key(user, poolId)); } catch { /* storage disabled */ }
}
export function preparePoolDraft(saved, tasks, addTaskId) {
  const owned = new Set(tasks.map(task => String(task.id)));
  const taskIds = [...new Set((saved?.taskIds || []).map(String).filter(id => owned.has(id)))];
  if (addTaskId != null && owned.has(String(addTaskId)) && !taskIds.includes(String(addTaskId))) taskIds.push(String(addTaskId));
  return { name: saved?.name ?? '', description: saved?.description ?? '', tags: fixedTags(saved?.tags), taskIds };
}
export const poolEditorPath = id => id && id !== 'new' ? `/pools/${encodeURIComponent(id)}/edit` : '/pools/new';

export function appendTaskToDraft(draft, taskId) {
  return { name: draft?.name ?? '', description: draft?.description ?? '', tags: fixedTags(draft?.tags),
    taskIds: [...new Set([...(draft?.taskIds || []).map(String), String(taskId)])] };
}
