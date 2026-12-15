import styles from "./ui.module.css";
export default function AuthCard({ title, children, footer, className = "" }) {
  return (
    <section className={`${styles.authCard} ${className}`} aria-label={title}>
      <h1 className={styles.authCardTitle}>{title}</h1>
      <div className={styles.authCardBody}>{children}</div>
      {footer && <footer className={styles.authCardFooter}>{footer}</footer>}
    </section>
  );
}
