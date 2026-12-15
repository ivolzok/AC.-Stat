import { useEffect, useState } from "react";
import { Link, useLocation } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { canManageProblems, problemsService } from "../services/problemsService.js";
import AddToPoolDialog from "../components/AddToPoolDialog.jsx";
import { platformLabel } from "../services/problemView.js";
import CatalogFilters from "../components/CatalogFilters.jsx";
import { emptyFilters, filterCatalog } from "../services/catalogFilters.js";
import styles from "./ProblemsPage.module.css";


export function Difficulty({ value, label = "Сложность" }) {
  if (!Number.isFinite(value)) return <span className={styles.noDifficulty}>—</span>;
  // Сложность теперь всегда нейтральна: без цветового ранжирования.
  return <span className={styles.difficulty} title={label}>{value}</span>;
}

export function TaskTags({tags,limit=4}) {
  const list=Array.isArray(tags)?tags:[];
  if(!list.length)return <span className={styles.noTags}>Без тегов</span>;
  return <span className={styles.tagLine}>{list.slice(0,limit).map(tag=><span className={styles.tag} key={tag}>{tag}</span>)}{list.length>limit&&<span className={styles.extraTag}>+{list.length-limit}</span>}</span>;
}

export default function ProblemsPage({ scope = "system" }) {
  const { user } = useAuth();
  const location = useLocation();
  const isMine = scope === "my";
  const manager = canManageProblems(user);
  const [result, setResult] = useState(null);
  const [poolTask, setPoolTask] = useState(null);
  const [filters,setFilters]=useState(emptyFilters);
  const params=new URLSearchParams(location.search);
  const returnPool=params.get("returnPool");
  const returnContest=params.get("returnContest");

  useEffect(()=>{let active=true;const request=isMine?problemsService.myList(user):problemsService.systemList(user);request.then(items=>{if(active)setResult({scope,locationKey:location.key,userId:user.id,items,error:''});}).catch(e=>{if(active)setResult({scope,locationKey:location.key,userId:user.id,items:[],error:e.message});});return ()=>{active=false;};},[user,isMine,scope,location.key]);
  const loading=result?.scope!==scope || result?.locationKey!==location.key || result?.userId!==user.id;
  const data=loading?[]:result.items, visible=filterCatalog(data,filters), loadError=loading?'':result.error;
  return (
    <main className={styles.page}>
      <div className={styles.pageTop}>
        <div>
          <h1>Библиотека задач</h1>
          <p>Системный каталог и собственные оценки задач.</p>
        </div>
        {manager && <Link className={styles.primaryButton} to={`/archive/add${location.search}`}>+ Добавить задачу по ссылке</Link>}
      </div>

      <nav className={styles.tabs} aria-label="Разделы библиотеки задач">
        <Link className={!isMine ? styles.activeTab : styles.tab} to={`/archive${location.search}`}>Системный архив</Link>
        {manager && <Link className={isMine ? styles.activeTab : styles.tab} to={`/my-problems${location.search}`}>Мой архив</Link>}
      </nav>

      <div className={styles.toolbar}>
        <span className={styles.resultsCount}>{loading ? "Загрузка..." : `Задач: ${visible.length}`}</span>
      </div>

      {returnPool && <Link className={styles.backLink} to={(returnPool === "new" ? "/pools/new" : `/pools/${encodeURIComponent(returnPool)}/edit`)+(returnContest?`?returnContest=${encodeURIComponent(returnContest)}`:"")}>Вернуться к редактору пула</Link>}

      <div className={styles.contentGrid}>
        <CatalogFilters value={filters} onChange={setFilters} items={data}/>
        <section className={styles.listPanel} aria-label={isMine ? "Мои оценённые задачи" : "Системные задачи"}>
          {loading ? <div className={styles.empty}><strong>Загружаем задачи...</strong></div> : loadError ? <div className={styles.empty} role="alert"><strong>Не удалось загрузить библиотеку</strong><p>{loadError}</p>{!user && <Link className={styles.textLink} to="/login">Войти в аккаунт</Link>}</div> : !visible.length ? (
            <div className={styles.empty}><strong>{data.length ? "Нет задач по выбранным фильтрам" : isMine ? "Ваш архив пока пуст" : "Задач пока нет"}</strong><p>{data.length ? "Измените или сбросьте фильтры." : isMine ? "Найдите системную задачу и добавьте её в свой архив." : "Добавьте задачу по ссылке."}</p>{!data.length && isMine && <Link to={`/archive${location.search}`} className={styles.textLink}>Перейти в системный архив</Link>}</div>
          ) : (
            <div className={styles.tableScroll}>
              <table className={styles.table}>
                <thead><tr><th>Задача</th><th>Источник</th><th>Сложность</th><th>Теги</th>{isMine && <th>Действие</th>}</tr></thead>
                <tbody>{visible.map((problem) => (
                  <tr key={problem.id} className={styles.clickableRow}>
                    <td className={styles.taskCell}>
                      <Link
                        to={`${isMine ? "/my-problems" : "/archive"}/${encodeURIComponent(problem.id)}${location.search}`}
                        className={styles.taskLink}
                        aria-label={`Открыть задачу «${problem.title}»`}
                      >{problem.title}</Link>
                      {problem.number && <span className={styles.taskNumber}>№ {problem.number}</span>}
                    </td>
                    <td><span className={styles.platformBadge}>{platformLabel(problem.platform)}</span></td>
                    <td><Difficulty value={problem.difficulty} /></td>
                    <td><TaskTags tags={problem.tags} limit={3}  /></td>
                    {isMine && <td><button type="button" className={styles.secondaryButton} onClick={() => setPoolTask(problem)}>+ Добавить в пул</button></td>}
                  </tr>
                ))}</tbody>
              </table>
            </div>
          )}
        </section>
      </div>
      {poolTask && <AddToPoolDialog task={poolTask} returnPool={returnPool} onClose={() => setPoolTask(null)} />}
    </main>
  );
}
