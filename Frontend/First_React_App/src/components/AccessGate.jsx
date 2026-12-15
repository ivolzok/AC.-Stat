import { Link, useLocation } from "react-router";
import styles from "./AccessGate.module.css";

export default function AccessGate({ teacher = false, compact = false }) {
  const location = useLocation();
  const content = <section className={styles.card}>
    {teacher && <div className={styles.icon} aria-hidden="true">♙</div>}
    <h1>{teacher ? 'Доступно преподавателям' : 'Войдите в аккаунт'}</h1>
    <p>{teacher ? 'Чтобы пользоваться этой функцией, смените тип аккаунта на преподавателя в профиле.' : 'Для доступа к этому разделу необходимо войти или зарегистрироваться.'}</p>
    <div className={styles.actions}>
      {teacher ? <Link to="/profile/edit" className={styles.primary}>Перейти в профиль</Link> : <>
        <Link to="/login" state={{ from: location.pathname + location.search }} className={styles.primary}>Войти</Link>
        <Link to="/register" className={styles.secondary}>Зарегистрироваться</Link>
      </>}
    </div>
  </section>;
  return compact ? content : <main className={styles.page}>{content}</main>;
}
