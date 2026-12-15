import styles from "./ui.module.css";

export default function Alert({ children, variant = "info", title }) {
  return (
    <div className={`${styles.alert} ${styles[`alert_${variant}`]}`} role={variant === "error" ? "alert" : "status"}>
      {title && <strong>{title}</strong>}
      <div>{children}</div>
    </div>
  );
}
