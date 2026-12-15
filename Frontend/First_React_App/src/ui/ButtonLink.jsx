import { Link } from "react-router";
import styles from "./ui.module.css";

export default function ButtonLink({ to, children, variant = "primary", size = "md", className = "", ...rest }) {
  return (
    <Link
      to={to}
      className={[styles.button, styles.buttonLink, styles[`button_${variant}`], styles[`size_${size}`], className].filter(Boolean).join(" ")}
      {...rest}
    >
      {children}
    </Link>
  );
}
