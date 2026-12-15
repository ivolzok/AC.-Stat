import styles from "./ui.module.css";
export default function Pill({ children, variant = "neutral" }) {
  return <span className={`${styles.pill} ${styles[`pill_${variant}`]}`}>{children}</span>;
}
