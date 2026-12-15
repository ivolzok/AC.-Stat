import { useId, useState } from "react";
import styles from "./ui.module.css";

export default function TextField({
  label, error, hint, id: suppliedId, type = "text", className = "", showPasswordToggle = false, ...rest
}) {
  const generatedId = useId();
  const id = suppliedId || generatedId;
  const [revealed, setRevealed] = useState(false);
  const canReveal = type === "password" && showPasswordToggle;
  const descriptionId = error || hint ? `${id}-description` : undefined;
  return (
    <div className={`${styles.fieldRow} ${className}`}>
      <label className={styles.fieldLabel} htmlFor={id}>{label}</label>
      <div className={styles.fieldControl}>
        <div className={styles.inputWrap}>
          <input
            id={id}
            type={canReveal && revealed ? "text" : type}
            className={`${styles.input} ${error ? styles.invalid : ""}`}
            aria-invalid={Boolean(error)}
            aria-describedby={descriptionId}
            {...rest}
          />
          {canReveal && (
            <button className={styles.reveal} type="button" onClick={() => setRevealed(value => !value)} aria-label={revealed ? "Скрыть пароль" : "Показать пароль"}>
              {revealed ? "Скрыть" : "Показать"}
            </button>
          )}
        </div>
        {error && <p id={descriptionId} className={styles.fieldError} role="alert">{error}</p>}
        {!error && hint && <p id={descriptionId} className={styles.fieldHint}>{hint}</p>}
      </div>
    </div>
  );
}
