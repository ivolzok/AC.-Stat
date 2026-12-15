import { ButtonLink } from "../ui/index.js";
import styles from "./pages.module.css";
export default function NotFoundPage() {
  return <main className={styles.content}><h1>Страница не найдена</h1><p className={styles.lead}>Проверьте адрес или вернитесь на главную.</p><ButtonLink to="/" size="sm">На главную</ButtonLink></main>;
}
