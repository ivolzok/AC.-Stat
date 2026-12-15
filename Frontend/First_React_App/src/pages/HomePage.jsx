import { useEffect, useState } from "react";
import { useAuth } from "../auth/AuthContext.jsx";
import { groupsService } from "../services/groupsService.js";
import { contestsService } from "../services/contestsService.js";
import { upcomingContests, formatDateTime } from "../services/contestsView.js";
import { useContestClock } from "../services/useContestClock.js";
import ContestStatus from "../components/ContestStatus.jsx";
import { Link } from "react-router";
import styles from "./HomePage.module.css";

const publications = [
  {
    id: 1,
    category: "О платформе",
    title: "Добро пожаловать в AC Stats",
    summary:
      "Рабочее пространство для преподавателей и участников спортивного программирования: задачи, учебные группы, пулы и контесты собраны в одном месте.",
    details:
      "Начните с библиотеки задач или создайте свою группу, чтобы организовать тренировочный процесс.",
    to: "/groups",
    linkText: "Перейти к группам",
  },
  {
    id: 2,
    category: "Возможности",
    title: "Задачи из Timus и ACMP",
    summary:
      "В библиотеке можно искать задачи из поддерживаемых систем, а затем собирать из них пулы для занятий и тренировок.",
    details:
      "Пулы помогут не собирать один и тот же набор задач заново для каждой группы.",
    to: "/archive",
    linkText: "Открыть задачи",
  },
  {
    id: 3,
    category: "Контесты",
    title: "Соревнования и таблица результатов",
    summary:
      "Создавайте контесты и следите за результатами в сводной таблице.",
    details:
      "Сравнивайте результаты участников и отслеживайте прогресс.",
    to: "/groups",
    linkText: "Перейти к группам",
  },
];

const sections = [
  { title: "Библиотека задач", subtitle: "Timus и ACMP", path: "/archive" },
  { title: "Пулы задач", subtitle: "Подборки для занятий", path: "/pools" },
  { title: "Мои группы", subtitle: "Участники и обучение", path: "/groups" },
];

export default function HomePage() {
  const { user, loading } = useAuth();
  return <Home key={`${user?.id ?? 'guest'}:${user?.status ?? ''}`} user={user} authLoading={loading} />;
}
function Home({ user, authLoading }) {
  const [contests, setContests] = useState([]);
  const [loading, setLoading] = useState(Boolean(user));
  const [error, setError] = useState('');
  const now = useContestClock();
  useEffect(() => {
    if (!user) return;
    let active = true;
    groupsService.list(user).then(groups => Promise.allSettled(groups.map(async group =>
      (await contestsService.list(user, group.id)).map(c => ({ ...c, groupId: group.id, groupName: group.name }))
    ))).then(results => {
      if (!active) return;
      setContests(results.flatMap(r => r.status === 'fulfilled' ? r.value : []));
      if (results.some(r => r.status === 'rejected')) setError('Не удалось загрузить часть контестов.');
    }).catch(() => { if (active) setError('Не удалось загрузить контесты.'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [user]);
  const upcoming = upcomingContests(contests, now);
  return (
    <main className={styles.page}>
      <div className={styles.columns}>
        <section className={styles.feedColumn} aria-label="Материалы платформы">
          <div className={styles.posts}>
            {publications.map((item) => (
                <article className={styles.post} key={item.id}>
                  <div className={styles.postMeta}>
                    <span className={styles.dot} aria-hidden="true" />
                    <span>{item.category}</span>
                    <span aria-hidden="true">·</span>
                    <span>AC Stats</span>
                  </div>
                  <h3><Link to={item.to}>{item.title}</Link></h3>
                  <p className={styles.postSummary}>{item.summary}</p>
                  <p className={styles.postDetail}>{item.details}</p>
                  <div className={styles.postFooter}>
                    <Link to={item.to} className={styles.textLink}>
                      {item.linkText}
                    </Link>
                  </div>
                </article>
            ))}
          </div>
        </section>

        <aside className={styles.sidebar} aria-label="Дополнительная информация">
          <section className={styles.sideCard}>
            <div className={styles.sideHeading}>
              <span className={styles.sideHeadingIcon} aria-hidden="true">◷</span>
              <h2>Ближайшие контесты</h2>
            </div>
            {error && <p className={styles.sideDescription} role="alert">{error}</p>}
            {authLoading || loading ? <p className={styles.sideDescription}>Загрузка…</p> : upcoming.length ? <div className={styles.sectionLinks}>
              {upcoming.map(c => <Link className={styles.sectionLink} key={`${c.groupId}:${c.id}`} to={`/groups/${encodeURIComponent(c.groupId)}/contests/${encodeURIComponent(c.id)}`}>
                <span className={styles.upcomingInfo}><strong>{c.name}</strong><small>{c.groupName}</small><small>{formatDateTime(c.startsAt)}</small><ContestStatus contest={c} now={now} /></span>
              </Link>)}
            </div> : <div className={styles.upcomingEmpty}>
              <span className={styles.emptyIcon} aria-hidden="true">◇</span>
              <strong>{user ? 'Нет текущих и ближайших контестов' : 'Контесты появятся здесь'}</strong>
              <p>{user ? 'Контесты ваших групп будут показаны здесь.' : 'Войдите, чтобы увидеть контесты своих групп.'}</p>
            </div>}
            <Link className={styles.sideFooterLink} to="/groups">Мои группы</Link>
          </section>

          <section className={styles.sideCard}>
            <div className={styles.sideHeading}>
              <span className={styles.sideHeadingIcon} aria-hidden="true">▤</span>
              <h2>Разделы платформы</h2>
            </div>
            <div className={styles.sectionLinks}>
              {sections.map((item) => (
                <Link key={item.path} to={item.path} className={styles.sectionLink}>
                  <span>
                    <strong>{item.title}</strong>
                    <small>{item.subtitle}</small>
                  </span>
                </Link>
              ))}
            </div>
          </section>

          <section className={styles.sideCard}>
            <div className={styles.sideHeading}>
              <span className={styles.sideHeadingIcon} aria-hidden="true">⌘</span>
              <h2>Поддерживаемые площадки</h2>
            </div>
            <div className={styles.platforms}>
              <span>Timus Online Judge</span>
              <span>ACMP</span>
            </div>
            <p className={styles.sideDescription}>Задачи из внешних систем — в единой библиотеке.</p>
          </section>
        </aside>
      </div>
    </main>
  );
}
