import styles from "./ui.module.css";

export default function Button({
  children, variant = "primary", size = "md", loading = false,
  fullWidth = false, type = "button", className = "", disabled = false, ...rest
}) {
  return (
    <button
      type={type}
      className={[styles.button, styles[`button_${variant}`], styles[`size_${size}`], fullWidth ? styles.fullWidth : "", className].filter(Boolean).join(" ")}
      disabled={disabled || loading}
      aria-busy={loading}
      {...rest}
    >
      {loading && <span className={styles.spinner} aria-hidden="true" />}
      {children}
    </button>
  );
}
