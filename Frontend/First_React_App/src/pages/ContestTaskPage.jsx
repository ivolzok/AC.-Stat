import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { contestsService } from '../services/contestsService.js';
import { platformLabel, safeSourceUrl } from '../services/problemView.js';
import ProblemStatement from "../components/problems/ProblemStatement.jsx";
import styles from './ProblemsPage.module.css';

export default function ContestTaskPage() {
  const params = useParams();
  const { user } = useAuth();
  return <Task key={`${user?.id}:${params.groupId}:${params.contestId}:${params.taskId}`} user={user} {...params} />;
}
function Task({ user, groupId, contestId, taskId }) {
  const [task, setTask] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    contestsService.task(user, groupId, contestId, taskId).then(found => {
      if (active) setTask(found);
    }).catch(e => { if (active) setError(e.message); }).finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [user, groupId, contestId, taskId]);
  const url = safeSourceUrl(task?.sourceUrl);
  return <main className={styles.page}>
    <Link className={styles.backLink} to={`/groups/${encodeURIComponent(groupId)}/contests/${encodeURIComponent(contestId)}`}>К контесту</Link>
    {loading ? <p>Загрузка…</p> : error ? <p role="alert">{error}</p> : task && <div className={styles.detailLayout}>
      <article className={styles.detailCard}>
        <div className={styles.detailHeading}><span className={styles.platformBadge}>{platformLabel(task.platform)}{task.number ? ` · № ${task.number}` : ''}</span><h1>{task.title || 'Задача'}</h1></div>
        <h2 className={styles.statementHeading}>Условие задачи</h2>
        <ProblemStatement value={task.statement || task.description} />
        {url && <a className={styles.sourceButton} href={url} target="_blank" rel="noopener noreferrer">Открыть оригинал</a>}
      </article>
      <aside className={styles.detailAside}><section className={styles.sideCard}><h2>Информация о задаче</h2><div className={styles.properties}>
        <div><span>Баллы</span><strong>{task.points ?? 'Нет данных'}</strong></div>
        <div><span>Оценка преподавателя</span><strong>{task.difficulty ?? task.rate ?? 'Нет данных'}</strong></div>
      </div>{Array.isArray(task.tags) && task.tags.length > 0 && <div className={styles.detailTags}><h2>Теги задачи</h2><p>{task.tags.join(', ')}</p></div>}</section></aside>
    </div>}
  </main>;
}
