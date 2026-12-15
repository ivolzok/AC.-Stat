import { useId } from "react";
import styles from "./ui.module.css";
export default function Checkbox({ label, id: suppliedId, ...rest }) {
  const generated = useId();
  return <label className={styles.checkboxRow} htmlFor={suppliedId || generated}>
    <input id={suppliedId || generated} type="checkbox" {...rest} />
    <span>{label}</span>
  </label>;
}
