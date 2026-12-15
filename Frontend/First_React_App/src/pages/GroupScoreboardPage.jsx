import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useParams } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { scoreboardService } from '../services/scoreboardService.js';
import { cellKey, cellPresentation, columnLetter, visibleScoreboard, totalPoints, displayResult, formatPoints } from '../services/scoreboardLogic.js';
import { ChoiceList } from '../components/SearchControls.jsx';
import styles from './GroupScoreboardPage.module.css';

export default function GroupScoreboardPage() {
  const { groupId } = useParams();
  const { user } = useAuth();
  return <GroupScoreboard key={`${user?.id}:${user?.status}:${groupId}`} user={user} groupId={groupId} />;
}
function GroupScoreboard({ user, groupId }) {
  const [group, setGroup] = useState(null);
  const [board, setBoard] = useState(null);
  const [selectedContests, setSelectedContests] = useState([]);
  const [selectedStudents, setSelectedStudents] = useState([]);
  const [onlySolved, setOnlySolved] = useState(false);
  const [includeAfter, setIncludeAfter] = useState(true);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    const response = await scoreboardService.load(user, groupId);
    setGroup(response.group);
    setBoard(response.board);
    setSelectedContests((old) => board && board.contests.every(c => old.includes(c.id)) ? response.board.contests.map(c => c.id) : old.filter(id => response.board.contests.some(c => c.id === id)));
    setSelectedStudents((old) => board && board.students.every(s => old.includes(s.id)) ? response.board.students.map(s => s.id) : old.filter(id => response.board.students.some(s => s.id === id)));
  }, [user, groupId, board]);

  useEffect(() => {
    let current = true;
    // Не сохраняем обновления от старого запроса после смены группы.
    scoreboardService.load(user, groupId)
      .then(({ group: nextGroup, board: nextBoard }) => {
        if (!current) return;
        setGroup(nextGroup);
        setBoard(nextBoard);
        setSelectedContests(nextBoard.contests.map((c) => c.id));
        setSelectedStudents(nextBoard.students.map((s) => s.id));
      })
      .catch((e) => { if (current) setError(e.message || 'Не удалось получить таблицу.'); })
      .finally(() => { if (current) setLoading(false); });
    return () => { current = false; };
  }, [groupId, user]);

  async function refresh() {
    if (refreshing) return;
    setRefreshing(true);
    setError('');
    try { await load(); }
    catch (e) { setError(e.message || 'Не удалось обновить таблицу.'); }
    finally { setRefreshing(false); }
  }

  const view = useMemo(() => board ? visibleScoreboard(board, selectedContests, selectedStudents) : null,
    [board, selectedContests, selectedStudents]);
  const resultsMap = useMemo(() => new Map((board?.results ?? []).map(entry => [cellKey(entry.studentId, entry.contestId, entry.taskId), entry])), [board]);
  const grouped = useMemo(() => (view?.contests ?? []).map(c => ({ ...c, tasks: c.tasks.map((t, i) => ({ ...t, letter: t.letter ?? columnLetter(i) })).filter(t => !onlySolved || view.students.some(s => displayResult(resultsMap.get(cellKey(s.id, c.id, t.id)), { onlySolved, includeAfter }))) })).filter(c => c.tasks.length), [view, resultsMap, onlySolved, includeAfter]);
  const taskCount = grouped.reduce((count, c) => count + c.tasks.length, 0);
  const totalStudents = board?.students.length ?? 0;
  const allContests = Boolean(board?.contests.length && selectedContests.length === board.contests.length);
  const allStudents = Boolean(totalStudents && selectedStudents.length === totalStudents);
  const add = (set, id) => set(old => [...new Set([...old, id])]);
  const remove = (set, id) => set(old => old.filter(value => value !== id));

  return <main className={styles.page}>
    <Link className={styles.back} to={`/groups/${encodeURIComponent(groupId)}`}>К группе</Link>
    <header className={styles.heading}>
      <div>
        <h1>Сводная таблица</h1>
        {group && <p>{group.name}</p>}
      </div>
      <button type="button" className={styles.refresh} onClick={refresh} disabled={refreshing || loading}>
        {refreshing ? 'Обновляем…' : 'Обновить'}
      </button>
    </header>
    {error && <p className={styles.error} role="alert">{error}</p>}
    {loading ? <p className={styles.loading} role="status">Загружаем таблицу группы…</p> : board && <>
      {(!board.contests.length || !board.contests.some((c) => c.tasks.length)) ? (
        <section className={styles.emptyState}>
          <h2>В группе пока нет задач для таблицы</h2>
          <p>Задачи появятся здесь после начала контеста.</p>
          <Link to={`/groups/${encodeURIComponent(groupId)}`} className={styles.backAction}>Вернуться в группу</Link>
        </section>
      ) : <>
        <section className={styles.filters} aria-label="Фильтры таблицы">
          <div className={styles.filterBlock}>
            <div className={styles.filterTitle}>
              <strong>Контесты</strong>
              <button type="button" className={styles.refresh} onClick={() => setSelectedContests(allContests ? [] : board.contests.map(c => c.id))}>{allContests ? 'Снять все' : 'Выбрать все'}</button>
            </div>
            <ChoiceList items={board.contests.map(c=>({id:c.id,label:c.name}))} included={selectedContests} selection placeholder="Найти контест" onInclude={id=>add(setSelectedContests,id)} onExclude={id=>remove(setSelectedContests,id)} />
          </div>
          <div className={styles.filterBlock}>
            <div className={styles.filterTitle}><strong>Участники</strong><button type="button" className={styles.refresh} onClick={() => setSelectedStudents(allStudents ? [] : board.students.map(s => s.id))}>{allStudents ? 'Снять всех' : 'Выбрать всех'}</button></div>
            <span className={styles.filterCount}>Выбрано: {selectedStudents.length} из {totalStudents}</span>
            <ChoiceList items={board.students.map(s=>({id:s.id,label:s.name}))} included={selectedStudents} selection placeholder="Найти студента" onInclude={id=>add(setSelectedStudents,id)} onExclude={id=>remove(setSelectedStudents,id)} />
          </div>
        </section>
        <section className={styles.displayFilters} aria-label="Отображение результатов">
          <label><input type="checkbox" checked={onlySolved} onChange={e => setOnlySolved(e.target.checked)} /> Только решённые задачи</label>
          <label><input type="checkbox" checked={includeAfter} onChange={e => setIncludeAfter(e.target.checked)} /> Показывать решения вне контеста и неудачные попытки</label>
        </section>
        {!includeAfter && <p className={styles.totalNote}>Показаны только успешные решения во время контеста. Время неудачных попыток сервер не передаёт.</p>}
        <p className={styles.totalNote}>Решения загружаются фоновым сервисом примерно раз в 15 минут. Кнопка «Обновить» показывает уже загруженные результаты.</p>
        <p className={styles.totalNote}>«Всего» — сумма баллов за задачи, решённые во время контестов группы, независимо от фильтров. Решения вне контеста отображаются без начисления баллов. </p>
        <div className={styles.tableToolbar}>
          <span>{view.students.length} студентов · {grouped.length} контестов · {taskCount} задач</span>
          <span className={styles.scrollHint}>Таблицу можно прокручивать по горизонтали</span>
        </div>
        {!taskCount && <p className={styles.totalNote}>Нет задач, соответствующих выбранным фильтрам.</p>}
        <div className={styles.tableScroll} role="region" tabIndex={0} aria-label="Сводная таблица результатов по контестам">
            <table className={styles.board}>
              <thead>
                <tr className={styles.firstHeader}>
                  <th scope="col" rowSpan={grouped.length ? 2 : 1} className={styles.studentHeading}>Студент</th>
                  <th scope="col" rowSpan={grouped.length ? 2 : 1} className={styles.totalHeading}>Всего</th>
                  {grouped.map((contest) => <th scope="colgroup" colSpan={contest.tasks.length} key={contest.id} title={contest.name} className={styles.contestHeading}>{contest.name}</th>)}
                </tr>
                {grouped.length > 0 && <tr className={styles.secondHeader}>
                  {grouped.flatMap((contest) => contest.tasks.map(task => (
                    <th key={`${contest.id}:${task.id}`} scope="col" title={`${contest.name}: ${task.title}`}>
                      <Link className={styles.taskLink} to={`/groups/${encodeURIComponent(groupId)}/contests/${encodeURIComponent(contest.id)}/tasks/${encodeURIComponent(task.id)}`}>{task.letter}</Link>
                      <span className={styles.taskCaption}>{task.title}</span><span className={styles.taskCaption}>{formatPoints(task.points)} б.</span>
                    </th>
                  )))}
                </tr>}
              </thead>
              <tbody>
                {view.students.map((student) => <tr key={student.id}>
                  <th scope="row" className={styles.studentCell}>
                    <strong><Link to={`/users/${encodeURIComponent(student.id)}`}>{student.name}</Link></strong>
                  </th>
                  <td className={styles.totalCell}>{formatPoints(totalPoints(board, student.id, resultsMap))}</td>
                  {grouped.flatMap((contest) => contest.tasks.map((task) => {
                    const item = displayResult(resultsMap.get(cellKey(student.id, contest.id, task.id)), { onlySolved, includeAfter });
                    const { text, kind, title } = cellPresentation(item);
                    return <td key={`${contest.id}:${task.id}`} className={styles[kind]} title={`${student.name}: ${task.title} — ${title}`} aria-label={`${student.name}, ${contest.name}, ${task.title}: ${title}`}>
                      {text || <span className={styles.blank} aria-hidden="true">·</span>}
                    </td>;
                  }))}
                </tr>)}
                {!view.students.length && <tr><td colSpan={taskCount + 2} className={styles.noStudents}>Нет студентов, соответствующих фильтру.</td></tr>}
              </tbody>
            </table>
          </div>
        <div className={styles.legend} aria-label="Обозначения в таблице">
          <span><b className={styles.legendSolved}>+</b> с первой попытки</span>
          <span><b className={styles.legendSolved}>+n</b> с (n+1)-й попытки</span>
          <span><b className={styles.legendFailed}>−</b> неудачная попытка</span>
          <span><b className={styles.legendUpsolved}>+</b> решено вне контеста</span>
        </div>
      </>}
    </>}
  </main>;
}
