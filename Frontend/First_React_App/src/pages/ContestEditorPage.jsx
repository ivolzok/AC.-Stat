import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { contestsService } from '../services/contestsService.js';
import { groupsService } from '../services/groupsService.js';
import { poolsService } from '../services/poolsService.js';
import { readPoints } from '../services/contestsLogic.js';
import { columnLetter } from '../services/scoreboardLogic.js';
import { toLocalInput, durationMinutes, endFromDuration } from '../services/contestsView.js';
import styles from './ContestsPage.module.css';

export default function ContestEditorPage() {
  const { groupId, contestId } = useParams();
  const { user } = useAuth();
  return <ContestEditor key={`${user?.id}:${user?.status}:${groupId}:${contestId ?? 'new'}`} groupId={groupId} contestId={contestId} />;
}
function ContestEditor({ groupId, contestId }) {
  const editing = Boolean(contestId);
  const { user } = useAuth();
  const navigate = useNavigate();
  const [params]=useSearchParams();
  const returnedId=params.get("poolId");
  const returnedName=params.get("poolName");
  const [group, setGroup] = useState(null);
  const [pools, setPools] = useState([]);
  const [snapshot, setSnapshot] = useState(null);
  const draftKey=`acstats_contest_draft:${user.id}:${groupId}`;
  const [draft] = useState(()=>{if(editing)return {};try{return JSON.parse(sessionStorage.getItem(draftKey)||'{}');}catch{return {};}});
  const [poolId, setPoolId] = useState(draft.poolId??'');
  const [name, setName] = useState(draft.name??'');
  const [description, setDescription] = useState(draft.description??'');
  const [startsAt, setStartsAt] = useState(draft.startsAt??'');
  const [endsAt, setEndsAt] = useState(draft.endsAt??'');
  const [points, setPoints] = useState(draft.points??{});
  const [duration, setDuration] = useState(draft.duration??'');
  const [dateMode, setDateMode] = useState(draft.dateMode??'end');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [unavailable, setUnavailable] = useState(false);
  const [fieldErrors,setFieldErrors]=useState({});
  const [selectedPool,setSelectedPool]=useState(null);
  const [poolLoading,setPoolLoading]=useState(Boolean(draft.poolId));

  useEffect(() => {
    let active = true;
    const load = async () => {
      try {
        const [groups, allPools, contest] = await Promise.all([
          groupsService.list(user), editing ? Promise.resolve([]) : contestsService.pools(user, groupId),
          editing ? contestsService.detail(user, groupId, contestId) : Promise.resolve(null),
        ]);
        if (!active) return;
        const selectedGroup = groups.find((g) => g.id === String(groupId));
        if (!selectedGroup || selectedGroup.myRole !== 'manager') throw new Error('Создавать контесты может только Manager группы.');
        setGroup(selectedGroup); setPools(allPools);
        if(!editing){
          const returned=allPools.find(p=>returnedId?p.id===returnedId:returnedName&&p.name===returnedName);
          const nextId=returned?.id || (allPools.some(p=>p.id===draft.poolId)?draft.poolId:'');
          setPoolId(nextId);setPoolLoading(Boolean(nextId));
          if(nextId!==draft.poolId)setPoints({});
        }
        if (contest) {
          setSnapshot({ taskIds: contest.taskIds, tasks: contest.tasks }); setName(contest.name); setDescription(contest.description);
          setStartsAt(toLocalInput(contest.startsAt)); setEndsAt(toLocalInput(contest.endsAt));
          setDuration(String(durationMinutes(contest.startsAt, contest.endsAt)));
        }
      } catch (e) { if (active) { setError(e.message || 'Не удалось загрузить редактор.'); setUnavailable(true); } }
      finally { if (active) setLoading(false); }
    };
    load();
    return () => { active = false; };
  }, [user, groupId, contestId, editing, draft.poolId, returnedId, returnedName]);

  useEffect(()=>{if(editing||!poolId||loading)return;let active=true;poolsService.detail(user,poolId).then(p=>{if(active)setSelectedPool(p);}).catch(e=>{if(active)setError(e.message);}).finally(()=>{if(active)setPoolLoading(false);});return()=>{active=false;};},[editing,user,poolId,loading]);
  useEffect(()=>{if(!editing&&!loading&&!unavailable)try{sessionStorage.setItem(draftKey,JSON.stringify({name,description,startsAt,endsAt,poolId,points,duration,dateMode}));}catch{/* storage unavailable */}},[editing,loading,unavailable,draftKey,name,description,startsAt,endsAt,poolId,points,duration,dateMode]);
  const pool=editing?snapshot:(selectedPool?.id===poolId?selectedPool:null);
  const poolTasks = pool?.tasks ?? [];
  const poolTaskIds = pool?.taskIds ?? [];
  const tasksById = new Map(poolTasks.map(task => [String(task.id), task]));
  const complete = poolTaskIds.length > 0 && poolTaskIds.every(id => readPoints(points[id]) !== null);
  function choosePool(id) {
    if (id === poolId) return;
    setPoolId(id); setSelectedPool(null); setPoolLoading(Boolean(id));
    const next = pools.find(p => String(p.id) === id);
    setPoints({});
    if (!name.trim()) setName(next?.name ?? '');
    setError('');
  }
  function changeStart(value) {
    setStartsAt(value);
    if (dateMode === 'duration') setEndsAt(endFromDuration(value, duration));
    else setDuration(String(durationMinutes(value, endsAt)));
  }
  function changeEnd(value) {
    setDateMode('end'); setEndsAt(value); setDuration(String(durationMinutes(startsAt, value)));
  }
  function changeDuration(value) {
    setDateMode('duration'); setDuration(value); setEndsAt(endFromDuration(startsAt, value));
  }

  async function save(event) {
    event.preventDefault();
    if (busy) return;
    const errors={};
    if(!name.trim()||name.trim().length>100)errors.name=['Укажите название (до 100 символов).'];
    if(description.trim().length>1000)errors.description=['Описание не должно превышать 1000 символов.'];
    if(!startsAt||!Number.isFinite(Date.parse(startsAt)))errors.startsAt=['Укажите начало.'];
    if(!endsAt||!Number.isFinite(Date.parse(endsAt))||Date.parse(endsAt)<=Date.parse(startsAt))errors.endsAt=['Окончание должно быть позже начала.'];
    if(!editing&&!pool)errors.pool=['Выберите пул задач.'];
    if(!editing&&pool&&!poolTaskIds.length)errors['pool.problems']=['Пул не должен быть пустым.'];
    if(!editing&&poolTaskIds.some(id=>readPoints(points[id])===null))errors['pool.problems.points']=['Заполните все баллы: целые числа от 1 до 100.'];
    if(Object.keys(errors).length){setFieldErrors(errors);setError(Object.values(errors).flat().join(' • '));return;}
    setError(''); setFieldErrors({}); setBusy(true);
    try {
      const values = { poolId, name, description, startsAt, endsAt, taskIds: poolTaskIds, points };
      const result = editing ? await contestsService.update(user, groupId, contestId, values, pool) :
        await contestsService.create(user, groupId, values, pool);
      if(!editing) { try { sessionStorage.removeItem(draftKey); } catch { /* storage unavailable */ } }
      navigate(editing ? `/groups/${encodeURIComponent(groupId)}/contests/${encodeURIComponent(result.id || contestId)}` : `/groups/${encodeURIComponent(groupId)}`, { replace: true });
    } catch (e) { setError(e.message || 'Не удалось сохранить контест.'); setFieldErrors(e.errors??{}); }
    finally { setBusy(false); }
  }

  const back = editing ? `/groups/${encodeURIComponent(groupId)}/contests/${encodeURIComponent(contestId)}` : `/groups/${encodeURIComponent(groupId)}`;
  const returnQuery=`?returnContest=${encodeURIComponent(`/groups/${groupId}/contests/new`)}`;
  return <main className={styles.page}>
    <Link className={styles.back} to={back}>{editing ? 'К контесту' : 'К группе'}</Link>
    <div className={styles.sectionHeader}><h1>{editing ? 'Редактирование контеста' : 'Создание контеста'}</h1></div>
    {loading ? <p className={styles.muted}>Загружаем данные...</p> : unavailable ? <div role="alert" className={styles.error}>{error}{!editing && user.status==='student' && <p>Создание контеста требует личного пула, доступного только преподавателю. <Link to="/profile/edit">Изменить тип аккаунта</Link></p>}</div> : <form onSubmit={save} noValidate className={styles.editor}>
      {error && <p className={styles.error} role="alert">{error}</p>}
      <div className={styles.editorMain}>
        <section className={styles.panel}>
          <div className={styles.panelHead}><h2>Общая информация</h2></div>
          <div className={styles.panelBody}>
            <label className={styles.field}><span>Группа</span><input className={styles.control} readOnly value={group?.name || ''} /></label>
            <label className={styles.field}><span>Название контеста *</span><input className={styles.control} aria-invalid={Boolean(fieldErrors.name)} maxLength={100} required value={name} onChange={(e) => setName(e.target.value)} placeholder="Например, Графы · практикум 1" /></label>
            <label className={styles.field}><span>Описание</span><textarea className={styles.textarea} aria-invalid={Boolean(fieldErrors.description)} maxLength={1000} rows={3} value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Тема занятия, инструкции участникам" /></label>
            <div className={styles.twoFields}>
              <label className={styles.field}><span>Начало *</span><input className={styles.control} required type="datetime-local" aria-invalid={Boolean(fieldErrors.startsAt)} value={startsAt} onChange={(e) => changeStart(e.target.value)} /></label>
              <label className={styles.field}><span>Окончание *</span><input className={styles.control} required type="datetime-local" aria-invalid={Boolean(fieldErrors.endsAt)} value={endsAt} onChange={(e) => changeEnd(e.target.value)} /></label>
            </div>
            <label className={styles.field}><span>Длительность (минуты)</span><input className={styles.control} type="number" min="1" step="1" value={duration} onChange={e => changeDuration(e.target.value)} placeholder="Например, 120" /></label>
          </div>
        </section>
        <section className={styles.panel}>
          <div className={styles.panelHead}><h2>Задачи из пула</h2></div>
          <div className={styles.panelBody}>
            {!editing && <label className={styles.field}><span>Исходный пул *</span><select className={styles.control} aria-invalid={Boolean(fieldErrors.pool || fieldErrors['pool.problems'])} value={poolId} onChange={e=>choosePool(e.target.value)} required><option value="">Выберите пул</option>{pools.map(p=><option key={p.id} value={p.id}>{p.name} · {p.taskCount} задач</option>)}</select></label>}
            {poolLoading && <p>Загружаем задачи пула…</p>}
            {!editing && <p className={styles.hint}><Link className={styles.textLink} to={`/pools/new${returnQuery}`}>+ Создать пул задач</Link></p>}
            {pool && <>
              <p className={styles.hint}>{editing ? 'Состав сохранён на момент создания контеста и не зависит от исходного пула.' : 'Все задачи выбранного пула войдут в контест в исходном порядке. Укажите баллы каждой задачи.'}</p>
              {!editing && <Link className={styles.textLink} to={`/pools/${encodeURIComponent(pool.id)}/edit${returnQuery}`}>Открыть редактор пула</Link>}
              <ol className={styles.problemList}>{poolTaskIds.map((id, index) => {
                const task = tasksById.get(id);
                return <li className={styles.problemRow} key={id}>
                  <span className={styles.taskNumber}>{task?.letter || columnLetter(index)}</span>
                  <div className={styles.taskName}><strong>{task?.title || 'Задача'}</strong></div>
                  {editing ? <span>{task?.points ?? '—'} б.</span> : <label className={styles.pointsField}><span>Баллы *</span><input className={styles.control} type="number" min="1" max="100" step="1" aria-invalid={Boolean(fieldErrors["pool.problems.points"]) || (points[id] != null && points[id] !== "" && readPoints(points[id])===null)} required aria-label={`Баллы: ${task?.title || id}`} value={points[id] ?? ''} onChange={e => setPoints(old => ({ ...old, [id]: e.target.value }))} /></label>}
                </li>;
              })}</ol>
              {!editing && <p className={styles.hint}>Заполнено: {poolTaskIds.filter(id => readPoints(points[id]) !== null).length} из {poolTaskIds.length}. Максимум: {complete ? poolTaskIds.reduce((sum,id)=>sum+Number(points[id]),0).toLocaleString('ru-RU', { maximumFractionDigits: 10 }) : '—'} б.</p>}
            </>}
          </div>
        </section>
      </div>
      {error && <p className={styles.error} role="alert">{error}</p>}
      <div className={styles.formFooter}><button className={styles.primary} type="submit" disabled={busy || poolLoading}>{busy ? 'Сохраняем...' : editing ? 'Сохранить изменения' : 'Создать контест'}</button><Link className={styles.secondary} to={back} onClick={()=>{if(!editing)sessionStorage.removeItem(draftKey);}}>Отмена</Link></div>
    </form>}
  </main>;
}
