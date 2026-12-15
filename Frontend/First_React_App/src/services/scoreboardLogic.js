import { readPoints } from './contestsLogic.js';
export const boardId = (value) => String(value ?? '');

export function columnLetter(index) {
  let n = Number(index) + 1;
  if (!Number.isInteger(n) || n < 1) return '?';
  let label = '';
  while (n > 0) {
    n -= 1;
    label = String.fromCharCode(65 + n % 26) + label;
    n = Math.floor(n / 26);
  }
  return label;
}

export function cellKey(studentId, contestId, taskId) {
  return JSON.stringify([boardId(studentId), boardId(contestId), boardId(taskId)]);
}

export function normalizeScoreboard(raw){
 if(!Array.isArray(raw?.students)||!Array.isArray(raw?.contests))throw new Error('Некорректный ответ таблицы.');
 const students=raw.students.map(x=>({id:String(x.id),name:x.name}));
 const contests=raw.contests.map(c=>({id:String(c.id),name:c.name,tasks:c.problems.map(t=>({id:String(t.id),letter:t.letter,title:t.problem.name,source:t.problem.site,points:readPoints(t.points)}))}));
 const results=raw.students.flatMap(s=>s.results.flatMap(x=>{const status=x.status==='success'?(x.attempts>1?`+${x.attempts-1}`:'+'):x.status==='failure'?'-':null;return status?[{studentId:String(s.id),contestId:String(x.contestId),taskId:String(x.contestProblemId),status,afterContest:x.status==='success'&&x.solvedAtContest===false}]:[];}));
 return {students,contests,results};
}
export function totalPoints(board, studentId, resultsMap = new Map(board.results.map(r => [cellKey(r.studentId, r.contestId, r.taskId), r]))) {
  let sum = 0;
  for (const contest of board.contests) for (const task of contest.tasks) {
    const result = resultsMap.get(cellKey(studentId, contest.id, task.id));
    if (!result?.status.startsWith('+') || result.afterContest) continue;
    if (task.points == null) return null;
    sum += task.points;
  }
  return sum;
}
export function displayResult(item, { onlySolved = false, includeAfter = true } = {}) {
  // The API has no failure timestamps; in-contest-only mode can show only confirmed in-contest successes.
  if (!item || (onlySolved && !item.status.startsWith('+')) || (!includeAfter && (item.afterContest || item.status === '-'))) return null;
  return item;
}
export function formatPoints(value) {
  return value == null ? '—' : Number(value).toLocaleString('ru-RU', { maximumFractionDigits: 10 });
}

export function visibleScoreboard(board, contestIds, studentIds) {
  const contestSet = new Set(contestIds.map(boardId));
  const studentSet = new Set(studentIds.map(boardId));
  return {
    ...board,
    contests: board.contests.filter((c) => contestSet.has(c.id)),
    students: board.students.filter((s) => studentSet.has(s.id)),
  };
}

export function cellPresentation(item) {
  if (!item || !item.status) return { text: '', kind: 'empty', title: 'Нет попыток' };
  if (item.status === '-') return { text: '-', kind: 'failed', title: 'Есть неуспешная попытка' };
  return {
    text: item.status,
    kind: item.afterContest ? 'upsolved' : 'solved',
    title: item.afterContest ? 'Решено вне времени контеста' :
      item.status === '+' ? 'Решено с первой попытки' : `Решено с ${Number(item.status.slice(1)) + 1}-й попытки`,
  };
}
