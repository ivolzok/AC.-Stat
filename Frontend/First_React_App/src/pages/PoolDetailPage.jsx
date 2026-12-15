import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { canManageProblems } from '../services/problemsService.js';
import { poolsService } from '../services/poolsService.js';
import styles from './PoolsPage.module.css';

export default function PoolDetailPage() {
  const { poolId } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();
  const modalRef = useRef(null);
  const [pool, setPool] = useState(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const canEdit = canManageProblems(user);

  useEffect(() => {
    if (!canEdit) return;
    let alive = true;
    poolsService.detail(user, poolId).then((item) => {
      if (alive) { setPool(item); setLoading(false); }
    }).catch((err) => { if (alive) { setError(err.message || 'Не удалось открыть пул.'); setLoading(false); } });
    return () => { alive = false; };
  }, [user, poolId, canEdit]);

  async function remove() {
    if (!pool || busy) return;
    setBusy(true); setError('');
    try {
      await poolsService.remove(user, pool.id);
      modalRef.current?.close();
      navigate('/pools', { replace: true });
    } catch (err) { setError(err.message || 'Не удалось удалить пул.'); }
    finally { setBusy(false); }
  }

  if (!canEdit) return <main className={styles.page}><div className={styles.emptyCard}>Просматривать и редактировать свои пулы может преподаватель.</div></main>;
  return <main className={styles.page}>
    <Link className={styles.backLink} to="/pools">Мои пулы</Link>
    {loading ? <div className={styles.emptyCard}>Загрузка пула...</div> : !pool ? <div className={styles.emptyCard} role="alert">{error || 'Пул не найден.'}</div> : <div className={styles.detailColumns}>
      <article className={styles.panel}>
        <div className={styles.poolDetailTitle}>
          <div><h1>{pool.name}</h1><p>{pool.taskCount} {pool.taskCount === 1 ? 'задача' : 'задач'}</p></div>
        </div>
        <div className={styles.detailBody}>
          {pool.description && <p className={styles.detailDescription}>{pool.description}</p>}
          <h2 className={styles.sectionHeading}>Теги</h2>
          <div className={styles.tagPills}>{pool.tags.length ? pool.tags.map((tag) => <span className={styles.tagPill} key={tag}>{tag}</span>) : <span className={styles.smallMuted}>Не указаны</span>}</div>
          <h2 className={styles.sectionHeading}>Задачи в пуле</h2>
          <ol className={styles.detailTasks}>
            {pool.taskIds.map((id, index) => {
              const task = pool.tasks.find((item) => String(item.id ?? item.problemId ?? item.ratedTaskId) === id) ?? pool.tasks[index];
              return <li key={id} className={styles.detailTaskRow}>
                <span className={styles.taskOrdinal}>{index + 1}</span>
                <span className={styles.taskInfo}>
                  {task?.missing ? <strong>{task.title}</strong> : <Link className={styles.taskLink} to={`/my-problems/${encodeURIComponent(id)}`}>{task?.title || `Задача ${id}`}</Link>}
                  <small>{task?.platform ? `${String(task.platform).toUpperCase()} · ` : ''}Сложность: {task?.difficulty ?? '—'}</small>
                </span>
              </li>;
            })}
            {!pool.taskIds.length && <li className={styles.placeholder}>Задач пока нет. Добавьте их при редактировании пула.</li>}
          </ol>
        </div>
      </article>
      <aside className={styles.panel}>
        <div className={styles.panelHead}><h2>Управление пулом</h2></div>
        <div className={styles.panelBody}>
          <p className={styles.panelHint}>Измените название, описание, теги или порядок задач.</p>
            <Link className={styles.primaryButton} to={`/pools/${encodeURIComponent(pool.id)}/edit`}>Редактировать пул</Link>
            <button type="button" className={styles.dangerLink} onClick={() => modalRef.current?.showModal()}>Удалить пул</button>
          {error && <p className={styles.error} role="alert">{error}</p>}
        </div>
      </aside>
    </div>}
    <dialog ref={modalRef} className={styles.modal} aria-labelledby="archive-pool-title">
      <div className={styles.modalContent}>
        <h2 id="archive-pool-title">Удалить пул?</h2>
        <p>Пул «{pool?.name}» будет удалён без возможности восстановления. Его задачи останутся в личном архиве, а созданные контесты сохранятся.</p>
        {error && <p className={styles.error} role="alert">{error}</p>}
        <div className={styles.modalActions}>
          <button type="button" className={styles.secondaryButton} disabled={busy} onClick={() => modalRef.current?.close()}>Отмена</button>
          <button type="button" className={styles.dangerButton} disabled={busy} onClick={remove}>{busy ? 'Удаляем...' : 'Удалить пул'}</button>
        </div>
      </div>
    </dialog>
  </main>;
}
