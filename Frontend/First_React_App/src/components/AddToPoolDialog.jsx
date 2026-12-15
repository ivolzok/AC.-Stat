import { useEffect, useRef, useState } from 'react';
import { useNavigate, useLocation } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { poolsService } from '../services/poolsService.js';
import { matchesSearch } from '../services/searchLogic.js';
import { poolEditorPath, readPoolDraft, savePoolDraft, appendTaskToDraft } from '../services/poolDrafts.js';
import { SearchInput } from './SearchControls.jsx';
import styles from '../pages/ProblemsPage.module.css';

export default function AddToPoolDialog({ task, returnPool, onClose }) {
  const { user } = useAuth();
  const navigate = useNavigate();
  const location=useLocation();
  const returnContest=new URLSearchParams(location.search).get("returnContest");
  const ref = useRef(null);
  const [pools, setPools] = useState([]);
  const [query, setQuery] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  useEffect(() => {
    const dialog = ref.current;
    dialog.showModal();
    let alive = true;
    poolsService.list(user).then(rows => { if (alive) setPools(rows); })
      .catch(err => { if (alive) setError(err.message || 'Не удалось загрузить пулы.'); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; if (dialog.open) dialog.close(); };
  }, [user]);
  async function select(id) {
    try {
      const draft=readPoolDraft(user,id) ?? (id==='new'?{name:'',description:'',tags:[],taskIds:[]}:await poolsService.detail(user,id));
      savePoolDraft(user, id, appendTaskToDraft(draft, task.id));
      onClose();
      navigate(poolEditorPath(id)+(returnContest?`?returnContest=${encodeURIComponent(returnContest)}`:""));
    } catch (err) { setError(err.message); }
  }
  const visible = pools.filter(pool => matchesSearch(pool.name, query)).sort((a, b) => a.name.localeCompare(b.name, 'ru'));
  const currentDraft = returnPool && readPoolDraft(user, returnPool);
  const draftNew = readPoolDraft(user, 'new');
  return <dialog ref={ref} className={styles.workDialog} aria-labelledby="add-pool-title" onCancel={e => { e.preventDefault(); onClose(); }}>
    <div className={styles.dialogBody}>
      <h2 id="add-pool-title">Добавить в пул</h2>
      <p className={styles.dialogHint}>{task.title}</p>
      {currentDraft && <button className={styles.primaryButton} type="button" onClick={() => select(returnPool)}>+ В текущий черновик: {currentDraft.name || 'Новый пул'}</button>}
      {(returnPool !== 'new' || !currentDraft) && <button className={styles.secondaryButton} type="button" onClick={() => select('new')}>{draftNew ? '+ В черновик нового пула' : '+ Создать новый пул'}</button>}
      <SearchInput value={query} onChange={setQuery} placeholder="Найти пул по названию" />
      {error && <p className={styles.errorText} role="alert">{error}</p>}
      {loading ? <p role="status">Загрузка пулов…</p> :
        <div className={styles.poolOptions}>
          {visible.map(pool => <div key={pool.id} className={styles.poolOption}><span><strong>{pool.name}</strong><small>{pool.taskCount} задач</small></span><button className={styles.secondaryButton} type="button" onClick={() => select(pool.id)}> {pool.taskIds.includes(String(task.id)) ? 'Открыть' : '+ Добавить'}</button></div>)}
          {!visible.length && <p className={styles.dialogHint}>Подходящих пулов нет.</p>}
        </div>}
      <div className={styles.formActions}><button type="button" className={styles.secondaryButton} onClick={onClose}>Отмена</button></div>
    </div>
  </dialog>;
}
