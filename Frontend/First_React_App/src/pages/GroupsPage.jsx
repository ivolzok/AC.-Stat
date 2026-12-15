import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { groupsService, isTeacher, roleLabel } from "../services/groupsService.js";
import { SearchInput } from "../components/SearchControls.jsx";
import styles from "./GroupsPage.module.css";

export default function GroupsPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [groups, setGroups] = useState([]);
  const [query, setQuery] = useState("");
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState("");
  const [showCreate, setShowCreate] = useState(false);
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [inviteText, setInviteText] = useState("");
  const [formError, setFormError] = useState("");
  const [joinError, setJoinError] = useState("");
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    let active = true;
    groupsService.list(user).then((data) => {
      if (active) { setGroups(data); setLoading(false); }
    }).catch((error) => {
      if (active) { setLoadError(error.message || "Не удалось загрузить группы."); setLoading(false); }
    });
    return () => { active = false; };
  }, [user]);

  async function createGroup(event) {
    event.preventDefault();
    if (saving) return;
    if (!name.trim()) { setFormError("Введите название группы."); return; }
    setSaving(true);
    setFormError("");
    try {
      await groupsService.create(user, { name: name.trim(), description: description.trim() });
      setName("");
      setDescription("");
      setShowCreate(false);
      try {setGroups(await groupsService.list(user));setLoadError("");} catch(e) {setLoadError("Группа создана, но список не удалось обновить: "+e.message);}
    } catch (error) {
      setFormError(error.message || "Не удалось создать группу.");
    } finally {
      setSaving(false);
    }
  }

  function openJoin(event) {
    event.preventDefault();
    if (!inviteText.trim()) { setJoinError("Вставьте ссылку приглашения."); return; }
    navigate("/groups/join", { state: { invitationLink: inviteText } });
  }

  return (
    <main className={styles.page}>
      <h1 className={styles.srOnly}>Мои группы</h1>
      <div className={styles.list}>
        {isTeacher(user) && (
          <section className={styles.createCard}>
            <button
              type="button"
              className={styles.createTrigger}
              aria-expanded={showCreate}
              onClick={() => { setShowCreate((old) => !old); setFormError(""); }}
            >
              <span className={styles.plusIcon} aria-hidden="true">+</span>
              <span className={styles.createText}><strong>Создать группу</strong><small>Добавьте учебную группу и пригласите участников</small></span>
            </button>
            {showCreate && (
              <form className={styles.createForm} onSubmit={createGroup}>
                <label className={styles.label} htmlFor="group-name">Название группы</label>
                <input id="group-name" className={styles.input} required autoFocus maxLength={100} value={name} onChange={(e) => setName(e.target.value)} placeholder="Например, Алгоритмы · 2026" />
                <label className={styles.label} htmlFor="group-description">Описание <span className={styles.optional}>необязательно</span></label>
                <textarea id="group-description" className={styles.textarea} rows={3} maxLength={1000} value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Коротко о группе" />
                {formError && <p className={styles.error} role="alert">{formError}</p>}
                <div className={styles.actions}>
                  <button type="submit" className={styles.primaryButton} disabled={saving}>{saving ? "Создаём..." : "Создать группу"}</button>
                  <button type="button" className={styles.ghostButton} onClick={() => { setShowCreate(false); setFormError(""); }}>Отмена</button>
                </div>
              </form>
            )}
          </section>
        )}

        <section className={styles.joinCard}>
          <div className={styles.joinTitle}>
            <span className={styles.joinIcon} aria-hidden="true"><svg width="21" height="21" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round"><path d="M10 13.5a4 4 0 0 0 5.7 0l3.3-3.3a4 4 0 0 0-5.7-5.7l-2 2"/><path d="M14 10.5a4 4 0 0 0-5.7 0L5 13.8a4 4 0 0 0 5.7 5.7l2-2"/></svg></span>
            <div><strong>Присоединиться к группе</strong><small>Вставьте ссылку, полученную от преподавателя</small></div>
          </div>
          <form className={styles.joinForm} onSubmit={openJoin}>
            <label className={styles.srOnly} htmlFor="group-invite-input">Ссылка приглашения</label>
            <input id="group-invite-input" className={styles.input} value={inviteText} onChange={(event) => { setInviteText(event.target.value); setJoinError(""); }} placeholder="Ссылка приглашения" />
            <button type="submit" className={styles.secondaryButton}>Продолжить</button>
          </form>
          {joinError && <p className={styles.error} role="alert">{joinError}</p>}
        </section>

        {loading && <p className={styles.inlineStatus} role="status">Загружаем группы...</p>}
        {loadError && <p className={styles.error} role="alert">{loadError}</p>}
        {!loading && !loadError && groups.length === 0 && (
          <div className={styles.empty}>
            <span className={styles.emptyGlyph} aria-hidden="true">▤</span>
            <strong>Пока нет групп</strong>
            <p>{isTeacher(user) ? "Создайте первую группу или присоединитесь по приглашению." : "Для вступления в группу воспользуйтесь ссылкой от преподавателя."}</p>
          </div>
        )}
        {groups.length > 0 && <SearchInput value={query} onChange={setQuery} placeholder="Найти группу" />}
        {groups.length > 0 && !groups.some(group => group.name.toLowerCase().includes(query.trim().toLowerCase())) && <p className={styles.inlineStatus}>Группы не найдены.</p>}
        {groups.filter(group => group.name.toLowerCase().includes(query.trim().toLowerCase())).map((group) => {
          const canManage = group.myRole === "manager";
          const Card = Link;
          const cardProps = { to: `/groups/${encodeURIComponent(group.id)}`,
            "aria-label": `Открыть группу «${group.name}»` };

          return (
            <Card
              key={group.id}
              className={`${styles.groupRow} ${styles.groupRowLink}`}
              {...cardProps}
            >
              <span className={styles.groupAvatar} aria-hidden="true">
                {group.name.trim().slice(0, 1).toUpperCase() || "Г"}
              </span>
              <div className={styles.groupDetails}>
                <h2>{group.name}</h2>
                {group.description && <p>{group.description}</p>}
                <div className={styles.tags}>
                  <span className={canManage ? styles.managerTag : styles.studentTag}>{roleLabel(group.myRole)}</span>

                </div>
              </div>
              {group.memberCount !== null && <span className={styles.memberCount}>Участников: {group.memberCount}</span>}
            </Card>
          );
        })}
      </div>

    </main>
  );
}
