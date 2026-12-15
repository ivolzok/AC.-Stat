import { useState } from "react";
import { fixedTags } from "../../services/systemTags.js";
import { useSystemTags } from "../../services/useSystemTags.js";
import { ChoiceList } from "../SearchControls.jsx";
import styles from "../../pages/ProblemsPage.module.css";
export default function ProblemEditor({ initialRate = 300, initialSelectedTags = [], requireTags = true, onSubmit, onCancel, busy = false, submitLabel = "Сохранить", children }) {
  const {systemTags,tagError,tagsLoading}=useSystemTags();
  const [rate, setRate] = useState(String(initialRate ?? 300));
  const [tags, setTags] = useState(() => fixedTags(initialSelectedTags));
  const [error, setError] = useState("");
  async function submit(event) {
    event.preventDefault();
    const value = Number(rate);
    if (!Number.isInteger(value) || value < 0 || value > 1000) { setError("Укажите целую сложность от 0 до 1000."); return; }
    if (requireTags && !tags.length) {setError("Выберите хотя бы один тег.");return;}
    setError("");
    try { await onSubmit({ rate: value, tags }); }
    catch (err) { setError(err.message || "Не удалось сохранить задачу."); }
  }
  return <form className={styles.editor} onSubmit={submit}>
    {children}
    <label className={styles.formField}><span>Ваша оценка сложности <span className={styles.required}>*</span></span>
      <input className={styles.input} value={rate} onChange={e => setRate(e.target.value)} type="number" min="0" max="1000" step="1" required disabled={busy} />
      <small>От 0 до 1000. Не изменяет системную сложность.</small>
    </label>
    <fieldset className={styles.tagsFieldset} disabled={busy}><legend>Теги задачи</legend>
      <ChoiceList items={systemTags} included={tags} selection disabled={busy} max={10} placeholder="Найти тег"
        onInclude={tag => setTags(prev => fixedTags([...prev, tag]))} onExclude={tag => setTags(prev => prev.filter(t => t !== tag))} />
      <small>Выбрано: {tags.length} из 10</small>
    </fieldset>
    {tagError && <p className={styles.errorText} role="alert">{tagError}</p>}
    {error && <p className={styles.errorText} role="alert">{error}</p>}
    <div className={styles.formActions}>
      {onCancel && <button type="button" onClick={onCancel} className={styles.secondaryButton} disabled={busy}>Отмена</button>}
      <button className={styles.primaryButton} type="submit" disabled={busy || tagsLoading || Boolean(tagError)}>{busy ? "Сохраняем..." : submitLabel}</button>
    </div>
  </form>;
}
