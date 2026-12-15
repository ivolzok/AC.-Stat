import { useId } from "react";
import styles from "./ui.module.css";

export default function SelectField({ label, options, error, id: suppliedId, ...rest }) {
  const generatedId = useId();
  const id = suppliedId || generatedId;
  return (
    <div className={styles.fieldRow}>
      <label className={styles.fieldLabel} htmlFor={id}>{label}</label>
      <div className={styles.fieldControl}>
        <select id={id} className={`${styles.select} ${error ? styles.invalid : ""}`} aria-invalid={Boolean(error)} aria-describedby={error ? `${id}-error` : undefined} {...rest}>
          {options.map(option => <option key={option.value} value={option.value}>{option.label}</option>)}
        </select>
        {error && <p id={`${id}-error`} className={styles.fieldError}>{error}</p>}
      </div>
    </div>
  );
}
