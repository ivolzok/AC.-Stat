import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { groupsService, roleLabel } from '../services/groupsService.js';
import { contestsService } from '../services/contestsService.js';
import { formatDateTime } from '../services/contestsView.js';
import ContestStatus from '../components/ContestStatus.jsx';
import { useContestClock } from '../services/useContestClock.js';
import styles from './ContestsPage.module.css';

export default function GroupOverviewPage() {
  const { groupId } = useParams();
  return <GroupOverview key={groupId} groupId={groupId} />;
}

function ActionIcon({ kind }) {
  return <span className={styles.overviewActionIcon} aria-hidden="true">
    <svg viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" focusable="false">
      {kind === 'scoreboard' ? <>
        <rect x="3" y="4" width="18" height="16" rx="2" />
        <path d="M3 9h18M10 9v11M3 14.5h18" />
      </> : <>
        <path d="M4 6h16M4 12h16M4 18h16" />
        <circle cx="8" cy="6" r="2" fill="var(--surface)" />
        <circle cx="16" cy="12" r="2" fill="var(--surface)" />
        <circle cx="10" cy="18" r="2" fill="var(--surface)" />
      </>}
    </svg>
  </span>;
}

function GroupOverview({ groupId }) {
  const { user } = useAuth();
  const [group, setGroup] = useState(null);
  const [contests, setContests] = useState([]);
  const [loading, setLoading] = useState(true);
  const [contestsLoading, setContestsLoading] = useState(true);
  const [error, setError] = useState('');
  const [contestsError, setContestsError] = useState('');
  useEffect(() => {
    let active = true;
    groupsService.detail(user, groupId)
      .then(selected => {
        if (!active) return;
        setGroup(selected);
        setError('');
      })
      .catch(e => { if (active) setError(e.message || 'Не удалось загрузить группу.'); })
      .finally(() => { if (active) setLoading(false); });
    contestsService.list(user, groupId)
      .then(items => {
        if (!active) return;
        setContests(items);
        setContestsError('');
      })
      .catch(e => { if (active) setContestsError(e.message || 'Не удалось загрузить контесты.'); })
      .finally(() => { if (active) setContestsLoading(false); });
    return () => { active = false; };
  }, [groupId, user]);

  const now = useContestClock();
  const canManage = group?.myRole === 'manager';
  const groupPath = `/groups/${encodeURIComponent(groupId)}`;
  return <main className={styles.page}>
    <Link className={styles.back} to="/groups">Мои группы</Link>
    {loading ? <p className={styles.muted}>Загружаем группу...</p> : error ? <p className={styles.error} role="alert">{error}</p> : group && <>
      <header className={styles.overviewHeader}>
        <div className={styles.groupTitle}>
          <span className={styles.groupInitial} aria-hidden="true">{group.name.slice(0, 1).toUpperCase()}</span>
          <div className={styles.overviewIdentity}>
            <h1>{group.name}</h1>
            {group.description && <p>{group.description}</p>}
            <div className={styles.overviewMeta}>
              <span className={styles.miniBadge}>{roleLabel(group.myRole)}</span>
              <span className={styles.muted}>Участников: {group.memberCount ?? '—'}</span>
            </div>
          </div>
        </div>
      </header>
      <nav className={styles.overviewActions} aria-label="Основные действия группы">
        <Link className={`${styles.overviewAction} ${styles.overviewActionPrimary}`} to={`${groupPath}/scoreboard`}>
          <ActionIcon kind="scoreboard" />
          <div className={styles.overviewActionText}>
            <h2>Сводная таблица</h2>
            <p>Результаты студентов, решённые задачи и баллы по всем контестам.</p>
          </div>
        </Link>
        {canManage && <Link className={styles.overviewAction} to={`${groupPath}/manage`}>
          <ActionIcon kind="settings" />
          <div className={styles.overviewActionText}>
            <h2>Управление группой</h2>
            <p>Редактирование группы, участники, роли и активные приглашения.</p>
          </div>
        </Link>}
      </nav>
      <section className={styles.overviewContests} aria-labelledby="group-contests-heading">
        <div className={`${styles.sectionHeader} ${styles.overviewContestsHeading}`}>
          <h2 id="group-contests-heading">Контесты группы</h2>
          {canManage && <Link className={styles.secondary} to={`${groupPath}/contests/new`}>+ Создать контест</Link>}
        </div>
        {contestsLoading ? <p className={styles.muted} role="status">Загружаем контесты...</p> : contestsError ? <p className={styles.error} role="alert">{contestsError}</p> : contests.length ? <div className={styles.cards}>
          {contests.map((contest) => <Link key={contest.id} className={styles.contestCard} to={`${groupPath}/contests/${encodeURIComponent(contest.id)}`}>
            <div className={styles.cardMain}>
              <strong>{contest.name}</strong>
              {contest.description && <p>{contest.description}</p>}
              <div className={styles.cardMeta}>
                <span>Начало: {formatDateTime(contest.startsAt)}</span>
                <span>Окончание: {formatDateTime(contest.endsAt)}</span>
              </div>
            </div>
            <span className={styles.cardSide}><ContestStatus contest={contest} now={now} /><span className={styles.muted}>Задач: {contest.taskCount}</span></span>
          </Link>)}
        </div> : <div className={styles.empty}>
          <strong>Контестов пока нет</strong>
          <p>{canManage ? 'Создайте первый контест на основе пула задач.' : 'Когда преподаватель создаст контест, он появится здесь.'}</p>
          {canManage && user.status === 'teacher' && <Link to="/pools" className={styles.textLink}>Посмотреть свои пулы</Link>}
        </div>}
      </section>
    </>}
  </main>;
}
