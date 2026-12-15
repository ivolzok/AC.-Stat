import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { groupsService } from '../services/groupsService.js';
import { contestsService } from '../services/contestsService.js';
import { formatDateTime } from '../services/contestsView.js';
import ContestStatus from '../components/ContestStatus.jsx';
import { useContestClock } from '../services/useContestClock.js';
import { columnLetter } from '../services/scoreboardLogic.js';
import styles from './ContestsPage.module.css';

export default function ContestDetailPage() {
  const { groupId, contestId } = useParams();
  const { user } = useAuth();
  return <ContestDetail key={`${user?.id}:${user?.status}:${groupId}:${contestId ?? 'new'}`} groupId={groupId} contestId={contestId} />;
}
function ContestDetail({ groupId, contestId }) {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [contest, setContest] = useState(null);
  const [group, setGroup] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [removing, setRemoving] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const dialog = useRef(null);

  useEffect(() => {
    let active = true;
    Promise.all([groupsService.list(user), contestsService.detail(user, groupId, contestId)])
      .then(([groups, detail]) => {
        if (!active) return;
        const selected = groups.find((g) => g.id === String(groupId));
        if (!selected) throw new Error('У вас нет доступа к группе.');
        setGroup(selected); setContest(detail);
      })
      .catch((err) => { if (active) setError(err.message || 'Не удалось открыть контест.'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [groupId, contestId, user]);
  useEffect(() => {
    if (confirmOpen && dialog.current && !dialog.current.open) dialog.current.showModal();
    if (!confirmOpen && dialog.current?.open) dialog.current.close();
  }, [confirmOpen]);

  async function removeContest() {
    setRemoving(true); setError('');
    try {
      await contestsService.remove(user, groupId, contestId);
      navigate(`/groups/${encodeURIComponent(groupId)}`, { replace: true });
    } catch (err) { setError(err.message || 'Не удалось удалить контест.'); setRemoving(false); setConfirmOpen(false); }
  }

  const manager = group?.myRole === 'manager';
  const names = new Map((contest?.tasks ?? []).map((task) => [String(task.id), task]));
  const now = useContestClock();
  const started=Boolean(contest && now>=Date.parse(contest.startsAt));
  const empty=Boolean(contest && !contest.tasks.length);
  const locked=!manager && !started;
  useEffect(()=>{if(!started||manager||!empty)return;let active=true;contestsService.detail(user,groupId,contestId).then(c=>{if(active)setContest(c);}).catch(e=>{if(active)setError(e.message);});return()=>{active=false;};},[started,manager,empty,user,groupId,contestId]);
  return <main className={styles.page}>
    <Link className={styles.back} to={`/groups/${encodeURIComponent(groupId)}`}>К контестам группы</Link>
    {loading ? <p className={styles.muted}>Загружаем контест...</p> : !contest ? <p className={styles.error} role="alert">{error}</p> : <>
      <div className={styles.sectionHeader}><div><h1>{contest.name}</h1><p className={styles.muted}>{group?.name}</p></div><ContestStatus contest={contest} now={now} /></div>
      <div className={styles.detailGrid}>
        <section className={styles.panel}>
          <div className={styles.panelHead}><h2>Задачи контеста</h2><span className={styles.miniBadge}>{contest.taskIds.length}</span></div>
          {contest.description && <p className={styles.description}>{contest.description}</p>}
          {locked ? <div className={styles.empty}><strong>Контест ещё не начался</strong><p>Задачи откроются после начала.</p></div> : contest.taskIds.length ? <ol className={styles.problemList}>
            {contest.taskIds.map((id, index) => {
              const task = names.get(String(id));
              return <li className={styles.problemRow} key={id}>
                <span className={styles.taskNumber}>{task?.letter || columnLetter(index)}</span>
                <div className={styles.taskName}><Link className={styles.textLink} to={`/groups/${encodeURIComponent(groupId)}/contests/${encodeURIComponent(contestId)}/tasks/${encodeURIComponent(id)}`}>{task?.title || 'Задача'}</Link>
                  <small>{task?.platform ? `${String(task.platform).toUpperCase()} · ` : ''}{task?.difficulty != null ? `Сложность ${task.difficulty}` : ''}</small>
                </div>
                <span className={styles.miniBadge}>{task?.points ?? "—"} б.</span>
              </li>;
            })}
          </ol> : <div className={styles.empty}><strong>Нет доступных задач</strong><p>В этом контесте пока нет задач.</p></div>}
        </section>
        <aside className={styles.panel}>
          <div className={styles.panelHead}><h2>Информация</h2></div>
          <div className={styles.panelBody}>
            <div className={styles.infoLine}><span>Начало</span><strong>{formatDateTime(contest.startsAt)}</strong></div>
            <div className={styles.infoLine}><span>Окончание</span><strong>{formatDateTime(contest.endsAt)}</strong></div>
            <div className={styles.infoLine}><span>Задач</span><strong>{locked ? "—" : contest.taskIds.length}</strong></div>
            {manager && <><p className={styles.hint}>Состав и баллы задач зафиксированы при создании.</p>
              <Link className={styles.primary} to={`/groups/${encodeURIComponent(groupId)}/contests/${encodeURIComponent(contestId)}/edit`}>Редактировать контест</Link>
              <button type="button" className={styles.dangerText} onClick={() => setConfirmOpen(true)}>Удалить контест</button></>}
          </div>
        </aside>
      </div>
      {error && <p className={styles.error} role="alert">{error}</p>}
      {confirmOpen && <dialog ref={dialog} className={styles.confirm} aria-labelledby="delete-contest-title" onCancel={(event) => { if (removing) event.preventDefault(); else setConfirmOpen(false); }}>
        <div className={styles.confirmBody}><h2 id="delete-contest-title">Удалить контест?</h2>
          <p>Контест «{contest.name}» будет удалён из группы. Пул задач при этом останется в вашем архиве.</p>
          <div className={styles.formFooter}><button type="button" disabled={removing} className={styles.secondary} onClick={() => setConfirmOpen(false)}>Отмена</button><button type="button" disabled={removing} className={styles.danger} onClick={removeContest}>{removing ? 'Удаление...' : 'Удалить'}</button></div>
        </div>
      </dialog>}
    </>}
  </main>;
}
