import { useState } from "react";
import { Link, useLocation, useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import ProblemEditor from "../components/problems/ProblemEditor.jsx";
import { canManageProblems, problemsService } from "../services/problemsService.js";
import styles from "./ProblemsPage.module.css";

export default function AddProblemPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [link, setLink] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const teacher = canManageProblems(user);

  async function add(values) {
    if (!link.trim()) { setError("Укажите ссылку на задачу."); return; }
    setBusy(true); setError("");
    try {
      const result = await problemsService.addExternal(user, { link: link.trim(), ...values });
      navigate(result?.id ? `/my-problems/${encodeURIComponent(result.id)}${location.search}` : `/my-problems${location.search}`, { replace: true });
    } catch (err) { setError(err.message || "Не удалось добавить задачу."); }
    finally { setBusy(false); }
  }

  return <main className={styles.page}>
    <Link to={`/archive${location.search}`} className={styles.backLink}>Вернуться в библиотеку</Link>
    <div className={styles.addPage}>
      <header className={styles.pageTop}><div><h1>Добавить задачу</h1><p>Если задачи ещё нет в каталоге, добавьте её по ссылке на источник.</p></div></header>
      <section className={styles.detailCard}>
        {!teacher ? <p>Добавление задач доступно после входа в аккаунт преподавателя.</p> : <>

          <ProblemEditor submitLabel="Добавить задачу" busy={busy} onSubmit={add} initialRate={300} initialSelectedTags={[]}>
            <label className={styles.formField}><span>Ссылка на задачу <span className={styles.required}>*</span></span>
              <input type="url" className={styles.input} value={link} onChange={(event) => setLink(event.target.value)} placeholder="https://acm.timus.ru/problem.aspx?space=1&num=1000" required disabled={busy} />
              <small>Поддерживаются Timus и ACMP. Выберите подходящие теги из системного справочника.</small>
            </label>
          </ProblemEditor>
          {error && <p className={styles.errorText} role="alert">{error}</p>}
        </>}
      </section>
    </div>
  </main>;
}
