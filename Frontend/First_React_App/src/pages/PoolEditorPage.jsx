import { useEffect, useMemo, useState } from 'react';
import { Link, useLocation, useNavigate, useParams } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { canManageProblems } from '../services/problemsService.js';
import { moveItem } from '../services/poolsLogic.js';
import { poolsService } from '../services/poolsService.js';
import { ChoiceList } from '../components/SearchControls.jsx';
import { readPoolDraft, savePoolDraft, clearPoolDraft, preparePoolDraft } from '../services/poolDrafts.js';
import {useSystemTags} from "../services/useSystemTags.js";
import { fixedTags } from '../services/systemTags.js';
import styles from './PoolsPage.module.css';

export default function PoolEditorPage() {
  const { user } = useAuth();
  const { poolId } = useParams();
  const location = useLocation();
  return <PoolEditor key={`${user?.id}:${poolId || "new"}:${location.key}`} user={user} poolId={poolId} />;
}
function PoolEditor({ user, poolId }) {
  const navigate = useNavigate();
  const editing = Boolean(poolId);
  const canEdit = canManageProblems(user);
  const [loading, setLoading] = useState(true);
  const [loadFailed, setLoadFailed] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [tags, setTags] = useState([]);
  const [taskIds, setTaskIds] = useState([]);
  const [restoredDraft, setRestoredDraft] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [myProblems, setMyProblems] = useState([]);
  const {systemTags,tagError,tagsLoading}=useSystemTags();
  const location=useLocation();
  const returnContest=new URLSearchParams(location.search).get("returnContest");
  const returnPath=returnContest && /^\/groups\/[^/]+\/contests\/new$/.test(returnContest)?returnContest:null;

  useEffect(() => {
    if (!canEdit) return;
    let active = true;
    const requests = [poolsService.myProblems(user), editing ? poolsService.detail(user, poolId) : Promise.resolve(null)];
    Promise.all(requests).then(([tasks, pool]) => {
      if (!active) return;
      setMyProblems(tasks);
      const draft = readPoolDraft(user, poolId);
      const values = preparePoolDraft(draft ?? pool, tasks);
      setName(values.name); setDescription(values.description); setTags(values.tags);
      setTaskIds(values.taskIds);
      setRestoredDraft(Boolean(draft));
      setDirty(Boolean(draft));
      setLoading(false);
    }).catch((err) => { if (active) { setError(err.message || 'Не удалось загрузить данные.'); setLoadFailed(true); setLoading(false); } });
    return () => { active = false; };
  }, [user, poolId, editing, canEdit]);

  useEffect(() => {
    if (!dirty || loading || loadFailed || !canEdit) return;
    try { savePoolDraft(user, poolId, { name, description, tags, taskIds }); }
    catch { /* The explicit archive transition reports storage errors. */ }
  }, [dirty, loading, loadFailed, canEdit, user, poolId, name, description, tags, taskIds]);

  const lookup = useMemo(() => new Map(myProblems.map((task) => [String(task.id), task])), [myProblems]);
  const chosen = taskIds.map((id) => lookup.get(id) ?? { id, title: 'Задача больше не доступна', missing: true });
  const available = myProblems;
  function visitArchive() {
    try {
      savePoolDraft(user, poolId, { name, description, tags, taskIds });
      navigate(`/my-problems?returnPool=${encodeURIComponent(poolId || 'new')}${returnPath ? '&returnContest='+encodeURIComponent(returnPath):''}`);
    } catch (err) { setError(err.message); }
  }
  function cancelDraft() { clearPoolDraft(user, poolId); }
  function addTask(id) { setDirty(true); setTaskIds((old) => old.includes(String(id)) ? old : [...old, String(id)]); }
  function removeTask(id) { setDirty(true); setTaskIds((old) => old.filter((entry) => entry !== String(id))); }
  function reorder(index, direction) { setDirty(true); setTaskIds((old) => moveItem(old, index, direction)); }

  async function submit(event) {
    event.preventDefault();
    if (busy) return;
    setError(''); setBusy(true);
    try {
      const values = { name, description, tags, taskIds };
      const saved = editing ? await poolsService.update(user, poolId, values, myProblems) : await poolsService.create(user, values, myProblems);
      clearPoolDraft(user, poolId);
      navigate(returnPath ? `${returnPath}?${new URLSearchParams(editing ? {poolId:String(poolId)} : {poolName:name.trim()})}` : (saved?.id || poolId ? `/pools/${encodeURIComponent(saved?.id || poolId)}` : "/pools"), { replace: true });
    } catch (err) { setError(err.message || 'Не удалось сохранить пул.'); }
    finally { setBusy(false); }
  }

  if (!canEdit) return <main className={styles.page}><div className={styles.emptyCard}>Создавать пулы может преподаватель.</div></main>;
  return <main className={`${styles.page} ${styles.editorPage}`}>
    <Link to={returnPath || (editing ? `/pools/${encodeURIComponent(poolId)}` : '/pools')} className={styles.backLink}>{returnPath ? "К созданию контеста" : editing ? 'К пулу' : 'Мои пулы'}</Link>
    {restoredDraft && !loading && <p className={styles.draftNote} role="status">Восстановлен черновик редактирования.</p>}
    <h1 className={styles.formTitle}>{editing ? 'Редактировать пул' : 'Создать пул'}</h1>
    {loading ? <div className={styles.emptyCard}>Загрузка...</div> : loadFailed ? <div role="alert" className={styles.emptyCard}>{error}</div> : <form onSubmit={submit} className={styles.editorGrid}>
      <div className={styles.editorMain}>
        <section className={styles.panel}>
          <div className={styles.panelHead}><h2>Основная информация</h2></div>
          <div className={styles.panelBody}>
            <label className={styles.field}><span>Название <span className={styles.required}>*</span></span><input className={styles.control} autoFocus required maxLength={100} placeholder="Например, Графы · базовый уровень" value={name} onChange={(e) => { setDirty(true); setName(e.target.value); }} /></label>
            <label className={styles.field}><span>Описание</span><textarea className={styles.textarea} maxLength={1000} rows={4} placeholder="Какие темы и навыки охватывает пул" value={description} onChange={(e) => { setDirty(true); setDescription(e.target.value); }} /></label>
          </div>
        </section>
        <section className={styles.panel}>
          <div className={styles.panelHead}><h2>Задачи пула <span className={styles.subdued}>{taskIds.length}</span></h2></div>
          <div className={styles.panelBody}>
            <p className={styles.panelHint}>Добавляйте задачи из личного архива и меняйте их порядок кнопками «Выше» и «Ниже».</p>
            <button type="button" className={styles.secondaryButton} onClick={visitArchive}>Вернуться в мой архив</button>
            {chosen.length ? <ol className={styles.chosenTasks}>
              {chosen.map((task, index) => <li key={task.id} className={styles.chosenRow}>
                <span className={styles.taskOrdinal}>{index + 1}</span>
                <span className={styles.taskInfo}><strong>{task.title}</strong><small>{task.platform ? `${String(task.platform).toUpperCase()} · ` : ''}{task.difficulty != null ? `Сложность ${task.difficulty}` : 'Сложность не указана'}</small></span>
                <span className={styles.taskActions}>
                  <button type="button" aria-label={`Поднять задачу ${task.title}`} title="Выше" disabled={index === 0} onClick={() => reorder(index, -1)}>Выше</button>
                  <button type="button" aria-label={`Опустить задачу ${task.title}`} title="Ниже" disabled={index === taskIds.length - 1} onClick={() => reorder(index, +1)}>Ниже</button>
                  <button type="button" aria-label={`Убрать задачу ${task.title} из пула`} title="Убрать" onClick={() => removeTask(task.id)}>−</button>
                </span>
              </li>)}
            </ol> : <p className={styles.placeholder}>Пока нет задач. Пул можно создать пустым и заполнить позже.</p>}
            <div className={styles.picker}>
              <strong>Добавить из моего архива</strong>
              <ChoiceList items={available.map(task => ({ id: String(task.id), label: `${task.title} · ${String(task.platform || '').toUpperCase()} · ${task.difficulty ?? '—'}` }))} included={taskIds} selection placeholder="Найти задачу" preserveOrder onInclude={addTask} onExclude={removeTask} />
            </div>
          </div>
        </section>
      </div>
      <aside className={styles.editorSide}>
        <section className={styles.panel}>
          <div className={styles.panelHead}><h2>Теги пула</h2></div>
          <div className={styles.panelBody}>
            <ChoiceList items={systemTags} included={tags} selection max={10} placeholder="Найти тег" onInclude={tag => { setDirty(true); setTags(prev => fixedTags([...prev, tag])); }} onExclude={tag => { setDirty(true); setTags(prev => prev.filter(t => t !== tag)); }} />
          </div>
        </section>
        <div className={styles.savePanel}>
          {tagError && <p className={styles.error} role="alert">{tagError}</p>}
          {error && <p className={styles.error} role="alert">{error}</p>}
          <button disabled={busy || tagsLoading || Boolean(tagError)} className={styles.primaryButton} type="submit">{busy ? 'Сохраняем...' : editing ? 'Сохранить изменения' : 'Создать пул'}</button>
          <Link to={returnPath || (editing ? `/pools/${encodeURIComponent(poolId)}` : '/pools')} className={styles.secondaryButton} onClick={cancelDraft}>Отмена</Link>
        </div>
      </aside>
    </form>}
  </main>;
}
