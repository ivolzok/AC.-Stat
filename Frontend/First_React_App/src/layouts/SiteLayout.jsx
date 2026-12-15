import { useState } from "react";
import { Link, NavLink, Outlet } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { getAvatarInitials, getFullName } from "../utils/profile.js";
import { readTheme, applyTheme } from "../styles/theme.js";
import styles from "./SiteLayout.module.css";

const navigation = [
  { to: "/", title: "Главная" },
  { to: "/archive", title: "Задачи" },
  { to: "/pools", title: "Пулы" },
  { to: "/groups", title: "Группы" },
];

export default function SiteLayout() {
  const { user } = useAuth();
  const [theme, setTheme] = useState(readTheme);
  const dark = theme === "dark";
  const toggleTheme = () => {
    const next = dark ? "light" : "dark";
    applyTheme(next);
    setTheme(next);
  };

  return (
    <div className={styles.site}>
      <header className={styles.header}>
        <div className={styles.inner}>
          <Link to="/" className={styles.brand} aria-label="AC Stats — главная">
            <span className={styles.brandSymbol} aria-hidden="true">AC</span>
            <span className={styles.brandName}>AC <strong>Stats</strong></span>
          </Link>

          <nav className={styles.navLinks} aria-label="Разделы сайта">
            {navigation.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.to === "/"}
                className={({ isActive }) =>
                  isActive ? `${styles.link} ${styles.active}` : styles.link
                }
              >
                {item.title}
              </NavLink>
            ))}
          </nav>

          <div className={styles.accountLinks}>
            {user ? (
              <Link
                to="/profile"
                className={styles.profileLink}
                title="Открыть профиль"
                aria-label={`Профиль пользователя ${getFullName(user) || "Профиль"}`}
              >
                <span className={styles.profileAvatar} aria-hidden="true">{getAvatarInitials(user)}</span>
                <span className={styles.profileName}>{getFullName(user) || "Профиль"}</span>
              </Link>
            ) : (
              <>
                <Link to="/login">Войти</Link>
                <Link className={styles.registerLink} to="/register">Регистрация</Link>
              </>
            )}
          </div>
          <button type="button" className={styles.themeToggle} onClick={toggleTheme}
            aria-label={dark ? "Включить светлую тему" : "Включить тёмную тему"}
            title={dark ? "Светлая тема" : "Тёмная тема"}>
            <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
              {dark ? <><circle cx="12" cy="12" r="4"/><path d="M12 2v2m0 16v2M2 12h2m16 0h2M4.93 4.93l1.42 1.42m11.3 11.3 1.42 1.42m0-14.14-1.42 1.42m-11.3 11.3-1.42 1.42"/></> : <path d="M20.9 13.35A9 9 0 0 1 10.65 3.1 9 9 0 1 0 20.9 13.35Z"/>}
            </svg>
          </button>
        </div>
      </header>
      <Outlet />
    </div>
  );
}
