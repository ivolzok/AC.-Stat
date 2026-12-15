import { useEffect, useRef, useState } from "react";
import { Link, useLocation, useNavigate, useParams } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import ProblemEditor from "../components/problems/ProblemEditor.jsx";
import { canManageProblems, problemsService } from "../services/problemsService.js";
import { Difficulty, TaskTags } from "./ProblemsPage.jsx";
import { platformLabel, safeSourceUrl } from "../services/problemView.js";
import AddToPoolDialog from "../components/AddToPoolDialog.jsx";
import ProblemStatement from "../components/problems/ProblemStatement.jsx";
import styles from "./ProblemsPage.module.css";

export default function ProblemDetailPage({ scope = "system" }) {
  const { problemId } = useParams();
  return <ProblemDetail key={`${scope}:${problemId}`} scope={scope} problemId={problemId} />;
}
function ProblemDetail({ scope, problemId }) {
  const { user } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const returnPool = new URLSearchParams(location.search).get("returnPool");
  const mine = scope === "my";
  const canEdit = canManageProblems(user);
  const [problem, setProblem] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [formOpen, setFormOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState("");
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [deleteError, setDeleteError] = useState("");
  const deleteDialog = useRef(null);
  const editDialog = useRef(null);
  const [poolOpen, setPoolOpen] = useState(false);

  useEffect(() => {
    if (formOpen && editDialog.current && !editDialog.current.open) editDialog.current.showModal();
  }, [formOpen]);

  useEffect(() => {
    if (confirmDelete && deleteDialog.current && !deleteDialog.current.open) {
      deleteDialog.current.showModal();
    }
  }, [confirmDelete]);

  useEffect(() => {
    let active = true;
    const request = mine ? problemsService.myDetail(user, problemId) : problemsService.systemDetail(user, problemId);
    request.then((data) => { if (active) { setProblem(data); setLoading(false); } })
      .catch((err) => { if (active) { setError(err.message || "Не удалось открыть задачу."); setLoading(false); } });
    return () => { active = false; };
  }, [user, problemId, mine]);

  async function save(form) {
    setBusy(true);
    setError("");
    try {
      const result = mine ? await problemsService.updateMine(user, problemId, form) : await problemsService.fork(user, problem, form);
      if (mine) {
        setProblem(result);
        setNotice("Изменения сохранены.");
        setFormOpen(false);
      } else {
        navigate(result?.id ? `/my-problems/${encodeURIComponent(result.id)}${location.search}` : `/my-problems${location.search}`, { replace: true });
      }
    } catch (err) { setError(err.message || "Не удалось сохранить задачу."); }
    finally { setBusy(false); }
  }

  async function remove() {
    setBusy(true); setDeleteError("");
    try { await problemsService.removeMine(user, problemId); navigate(`/my-problems${location.search}`, { replace: true }); }
    catch (err) { setDeleteError(err.message || "Не удалось удалить задачу."); setBusy(false); }
  }

  return (
    <main className={styles.page}>
      <Link to={mine ? `/my-problems${location.search}` : `/archive${location.search}`} className={styles.backLink}>{mine ? "Мой архив" : "Системный архив"}</Link>
      {loading ? <div className={styles.detailCard}>Загрузка...</div> : !problem ? <div className={styles.detailCard} role="alert">{error}</div> : (
        <div className={styles.detailLayout}>
          <article className={styles.detailCard}>
            <div className={styles.detailHeading}>
              <span className={styles.platformBadge}>{platformLabel(problem.platform)}{problem.number ? ` · № ${problem.number}` : ""}</span>
              <h1>{problem.title}</h1>
            </div>

            <h2 className={styles.statementHeading}>Условие задачи</h2>
            <ProblemStatement value={problem.statement || problem.description} />
            {safeSourceUrl(problem.sourceUrl) && <a className={styles.sourceButton} href={safeSourceUrl(problem.sourceUrl)} target="_blank" rel="noopener noreferrer">Открыть условие на {platformLabel(problem.platform)}</a>}
          </article>
          <aside className={styles.detailAside}>
            <section className={styles.sideCard}><h2>Информация о задаче</h2>
            <div className={styles.properties}>
              <div><span>Сложность {mine ? "(моя)" : "(системная)"}</span><strong><Difficulty value={problem.difficulty} /></strong></div>
              {mine && <div><span>Системная сложность</span><strong><Difficulty value={problem.systemDifficulty} /></strong></div>}
              <div><span>Площадка-источник</span><strong>{platformLabel(problem.platform)}</strong></div>
            </div>
            <div className={styles.detailTags}><h2>{mine ? "Выбранные теги" : "Системные теги"}</h2><TaskTags tags={problem.tags} limit={20} /></div>
            {mine && problem.systemTags.length > 0 && <div className={styles.detailTags}><h2>Системные теги</h2><TaskTags tags={problem.systemTags} limit={20} /></div>}
            </section>
            <section className={styles.sideCard}>
              <h2>{mine ? "Моя задача" : "Добавить в мой архив"}</h2>
              {!user ? <p>Войдите, чтобы сохранять задачи в личном архиве.</p> : !canEdit ? <p>Оценивать и сохранять задачи может преподаватель.</p> : <>
                <p>{mine ? "Вы можете изменить оценку сложности и набор тегов из системного справочника." : "Создайте собственную оценённую копию. Исходная задача останется без изменений."}</p>
                {!formOpen && (mine || !problem.isForked) && <button type="button" className={styles.primaryButton} onClick={() => { setFormOpen(true); setNotice(""); }}>{mine ? "Редактировать оценку" : "Оценить и форкнуть"}</button>}
                {!mine && problem.isForked && <Link className={styles.secondaryButton} to="/my-problems">Уже в моём архиве</Link>}
                {mine && <button type="button" className={styles.secondaryButton} onClick={() => setPoolOpen(true)}>+ Добавить в пул</button>}
                {mine && !formOpen && <button type="button" className={styles.dangerText} disabled={busy} onClick={() => { setDeleteError(""); setConfirmDelete(true); }}>Удалить из моего архива</button>}
              </>}
              {notice && <p role="status" className={styles.successText}>{notice}</p>}
              {error && !formOpen && <p role="alert" className={styles.errorText}>{error}</p>}
            </section>
            {mine && confirmDelete && (
              <dialog
                ref={deleteDialog}
                className={styles.confirmDialog}
                aria-labelledby="delete-problem-title"
                aria-describedby="delete-problem-description"
                onCancel={(event) => {
                  if (busy) event.preventDefault();
                  else setConfirmDelete(false);
                }}
                onClose={() => setConfirmDelete(false)}
              >
                <div className={styles.confirmBody}>
                  <div className={styles.confirmIcon} aria-hidden="true">!</div>
                  <h2 id="delete-problem-title">Удалить из моего архива?</h2>
                  <p id="delete-problem-description">
                    Задача «{problem.title}» будет удалена из личного архива и пулов.
                    Системная задача и ранее созданные контесты сохранятся.
                  </p>
                  {deleteError && <p className={styles.errorText} role="alert">{deleteError}</p>}
                  <div className={styles.confirmActions}>
                    <button type="button" className={styles.secondaryButton} disabled={busy}
                      onClick={() => setConfirmDelete(false)}>Отмена</button>
                    <button type="button" className={styles.deleteButton} disabled={busy}
                      onClick={remove}>{busy ? "Удаляем..." : "Удалить из архива"}</button>
                  </div>
                </div>
              </dialog>
            )}
            {formOpen && <dialog ref={editDialog} className={styles.workDialog} aria-labelledby="edit-problem-title" onCancel={e => { e.preventDefault(); if (!busy) { setFormOpen(false); setError(""); } }}>
              <div className={styles.dialogBody}>
                <h2 id="edit-problem-title">{mine ? "Редактировать оценку" : "Добавить в мой архив"}</h2>
                <ProblemEditor key={problem.id} initialRate={problem.difficulty ?? 300} initialSelectedTags={mine ? problem.tags : []} requireTags={!mine} onSubmit={save} onCancel={() => { setFormOpen(false); setError(""); }} busy={busy} submitLabel={mine ? "Сохранить изменения" : "Добавить в мой архив"} />
                {error && <p className={styles.errorText} role="alert">{error}</p>}
              </div>
            </dialog>}
            {poolOpen && <AddToPoolDialog task={problem} returnPool={returnPool} onClose={() => setPoolOpen(false)} />}
          </aside>
        </div>
      )}
    </main>
  );
}
