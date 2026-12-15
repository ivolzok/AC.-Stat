import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { externalPlatformUrl, getAvatarInitials, getFullName, getRole, normalizePlatforms } from "../utils/profile.js";
import { Pill } from "../ui/index.js";
import styles from "./ProfilePage.module.css";

const platforms = [{ key: "timus", label: "Timus" }, { key: "acmp", label: "ACMP" }];

function InfoRow({ title, value }) {
  return (
    <div className={styles.infoRow}>
      <dt>{title}</dt>
      <dd>{value || <span className={styles.missing}>Не указано</span>}</dd>
    </div>
  );
}

export default function ProfilePage() {
  const { user, signOut, getTestingAccounts } = useAuth();
  const navigate = useNavigate();
  const [accounts, setAccounts] = useState([]);
  const [accountsState, setAccountsState] = useState("loading");
  const fullName = getFullName(user);
  const [logoutBusy, setLogoutBusy] = useState(false);

  useEffect(() => {
    let active = true;
    getTestingAccounts()
      .then((value) => {
        if (active) { setAccounts(normalizePlatforms(value)); setAccountsState("ready"); }
      })
      .catch(() => { if (active) setAccountsState("error"); });
    return () => { active = false; };
  }, [getTestingAccounts]);


  async function logout() {
    if (logoutBusy) return;
    setLogoutBusy(true);
    try { await signOut(); } catch { /* Локальная авторизация уже очищена */ }
    navigate("/login", { replace: true });
  }

  return (
    <main className={styles.page}>
      <section className={styles.identityCard} aria-label="Профиль пользователя">
        <div className={styles.cover} />
        <div className={styles.identityContent}>
          <span className={styles.largeAvatar} aria-hidden="true">{getAvatarInitials(user)}</span>
          <div className={styles.identityText}>
            <h1>{fullName || "ФИО не указано"}</h1>
            <div className={styles.identityMeta}>
              <Pill variant="success">{getRole(user)}</Pill>
            </div>
          </div>
          <div className={styles.identityActions}>
            <Link to="/profile/edit" className={styles.primaryAction}>Редактировать профиль</Link>
            <button type="button" className={styles.secondaryAction} onClick={logout} disabled={logoutBusy}>{logoutBusy ? "Выходим..." : "Выйти из аккаунта"}</button>
          </div>
        </div>
      </section>

      <div className={styles.columns}>
        <div className={styles.mainColumn}>
          <section className={styles.panel}>
            <div className={styles.panelHeading}><h2>Основная информация</h2></div>
            <dl className={styles.infoList}>
              <InfoRow title="ФИО" value={fullName} />
              <InfoRow title="Организация" value={user?.organization} />
              <InfoRow title="Тип аккаунта" value={getRole(user)} />
            </dl>
          </section>

          <section className={styles.panel}>
            <div className={styles.panelHeading}>
              <h2>Аккаунты на площадках</h2>
            </div>
            <div className={styles.platformGrid}>
              {platforms.map(({ key, label }) => {
                const found = accounts.find((entry) => String(entry.platform || "").toLowerCase() === key);
                const href = externalPlatformUrl(found?.link || found?.url);
                return (
                  <div className={styles.platformCard} key={key}>
                    <div className={styles.platformLogo}>{label === "Timus" ? "T" : "A"}</div>
                    <div className={styles.platformDetails}>
                      <strong>{label}</strong>
                      {accountsState === "loading" ? <span>Загружаем...</span> :
                        accountsState === "error" ? <span>Не удалось получить данные</span> :
                          href ? <a href={href} target="_blank" rel="noopener noreferrer">Открыть профиль</a> :
                            <span>Не привязан</span>}
                    </div>
                    {accountsState === "ready" && <Link to="/profile/platforms" className={styles.platformConnect}>{href ? "Изменить" : "Привязать"}</Link>}
                  </div>
                );
              })}
            </div>
          </section>

          <section className={styles.panel}>
            <div className={styles.panelHeading}><h2>Группы</h2></div>
            <div className={styles.groupsRow}>
              <div className={styles.groupsIcon} aria-hidden="true">♧</div>
              <div><strong>Ваши учебные группы</strong><p>Список групп, участников и контестов доступен в соответствующем разделе.</p></div>
              <Link to="/groups" className={styles.secondaryAction}>Мои группы</Link>
            </div>
          </section>
        </div>

        <aside className={styles.aside} aria-label="Управление профилем">
          <section className={styles.panel}>
            <div className={styles.panelHeading}><h2>Типы аккаунтов</h2></div>
            <div className={styles.roleDescriptions}>
              <strong>Студент</strong><p>Участвует в группах, контестах и просматривает результаты.</p>
              <strong>Преподаватель</strong><p>Работает с архивом задач и пулами, создаёт группы. Управление группой определяется ролью Manager, независимо от типа аккаунта.</p>
            </div>
          </section>

        </aside>
      </div>
    </main>
  );
}
