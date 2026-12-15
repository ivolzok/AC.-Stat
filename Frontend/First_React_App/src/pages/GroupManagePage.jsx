import { useEffect, useRef, useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { groupsService, roleLabel } from "../services/groupsService.js";
import { SearchInput } from "../components/SearchControls.jsx";
import styles from "./GroupsPage.module.css";

export default function GroupManagePage() {
  const { groupId } = useParams();
  return <GroupManager key={groupId} groupId={groupId} />;
}

function GroupManager({ groupId }) {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [group, setGroup] = useState(null);
  const [members, setMembers] = useState([]);
  const [invites, setInvites] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState("");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);
  const [role, setRole] = useState("student");
  const [maxUses, setMaxUses] = useState("50");
  const [query, setQuery] = useState("");
  const [editing, setEditing] = useState(false);
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [pending, setPending] = useState(null);
  const [confirmError, setConfirmError] = useState("");
  const dialog = useRef(null);

  useEffect(() => {
    let active = true;
    async function load() {
      try {
        const selected = await groupsService.detail(user, groupId);
        if (selected.myRole !== "manager") throw new Error("Управление группой доступно только Manager.");
        const [rows, links] = await Promise.all([groupsService.members(user, groupId), groupsService.listInvites(user, groupId)]);
        if (active) {
          setGroup(selected); setName(selected.name); setDescription(selected.description);
          setMembers(rows); setInvites(links);
        }
      } catch (e) { if (active) setLoadError(e.message || "Не удалось открыть группу."); }
      finally { if (active) setLoading(false); }
    }
    load();
    return () => { active = false; };
  }, [groupId, user]);

  useEffect(() => {
    if (pending && dialog.current && !dialog.current.open) dialog.current.showModal();
  }, [pending]);

  async function perform(action, message) {
    if (busy) return;
    setBusy(true); setError(""); setNotice("");
    try { await action(); setNotice(message); }
    catch (e) { setError(e.message || "Не удалось выполнить действие."); }
    finally { setBusy(false); }
  }

  async function refreshMembers() {
    const rows = await groupsService.members(user, groupId);
    setMembers(rows);
    setGroup(old => ({ ...old, memberCount: rows.length }));
  }

  function createInvite(event) {
    event.preventDefault();
    perform(async () => {
      await groupsService.createInvite(user, groupId, role, maxUses);
      setInvites(await groupsService.listInvites(user, groupId));
    }, "Ссылка создана.");
  }

  function saveGroup(event) {
    event.preventDefault();
    perform(async () => {
      const updated = await groupsService.update(user, groupId, { name, description });
      setGroup(updated); setEditing(false);
    }, "Настройки группы сохранены.");
  }

  function ask(action, title, text, danger = false) {
    setConfirmError(""); setPending({ action, title, text, danger });
  }

  async function confirm() {
    if (!pending || busy) return;
    setBusy(true); setConfirmError(""); setNotice(""); setError("");
    try { await pending.action(); setPending(null); setNotice("Изменения сохранены."); }
    catch (e) { setConfirmError(e.message || "Не удалось выполнить действие."); }
    finally { setBusy(false); }
  }

  function askRole(member) {
    if (member.role !== "student") return;
    const next = "manager";
    ask(async () => {
      await groupsService.changeMemberRole(user, groupId, member.id, next);
      await refreshMembers();
    }, `Назначить ${roleLabel(next)}?`, `Участник «${member.name}» получит роль ${roleLabel(next)} в этой группе. Вернуть роль Student или удалить этого менеджера впоследствии нельзя.`);
  }

  async function copyLink(link) {
    try { await navigator.clipboard.writeText(link); setNotice("Ссылка скопирована."); }
    catch { setNotice("Не удалось скопировать автоматически. Выделите ссылку и скопируйте вручную."); }
  }

  const visibleMembers = members.filter(member => member.name.toLowerCase().includes(query.trim().toLowerCase()));
  return <main className={styles.page}>
    <Link to={`/groups/${encodeURIComponent(groupId)}`} className={styles.backLink}>К группе</Link>
    {loading ? <p className={styles.inlineStatus}>Загружаем данные...</p> : !group ? <p className={styles.error} role="alert">{loadError}</p> : <>
      <div className={styles.manageHeading}>
        <div><h1>{group.name}</h1>{group.description && <p>{group.description}</p>}</div>
        <span className={styles.managerTag}>Manager</span>
      </div>
      {error && <p className={styles.error} role="alert">{error}</p>}
      {notice && <p className={styles.promotionSuccess} role="status">{notice}</p>}
      <section className={`${styles.panel} ${styles.settingsPanel}`}>
        <div className={styles.panelHeader}><h2>Настройки группы</h2></div>
        <div className={styles.panelBody}>
          {editing ? <form className={styles.settingsForm} onSubmit={saveGroup}>
            <label htmlFor="edit-group-name" className={styles.label}>Название группы</label>
            <input id="edit-group-name" className={styles.input} maxLength={100} required value={name} onChange={e => setName(e.target.value)} />
            <label htmlFor="edit-group-description" className={styles.label}>Описание</label>
            <textarea id="edit-group-description" className={styles.textarea} rows={3} maxLength={1000} value={description} onChange={e => setDescription(e.target.value)} />
            <div className={styles.actions}>
              <button className={styles.primaryButton} disabled={busy}>Сохранить</button>
              <button type="button" className={styles.ghostButton} disabled={busy} onClick={() => setEditing(false)}>Отмена</button>
            </div>
          </form> : <div className={styles.actions}>
            <button type="button" className={styles.secondaryButton} disabled={busy} onClick={() => { setName(group.name); setDescription(group.description); setEditing(true); }}>Редактировать группу</button>
            <button type="button" className={styles.dangerButton} disabled={busy} onClick={() => ask(async () => {
              await groupsService.remove(user, groupId); navigate("/groups", { replace: true });
            }, "Удалить группу?", `Группа «${group.name}», её приглашения и контесты будут удалены. Личные задачи и пулы сохранятся. Действие необратимо.`, true)}>Удалить группу</button>
          </div>}
        </div>
      </section>
      <div className={styles.manageColumns}>
        <section className={styles.panel}>
          <div className={styles.panelHeader}><h2>Пригласить участников</h2></div>
          <div className={styles.panelBody}>
            <form onSubmit={createInvite} className={styles.settingsForm}>
              <fieldset className={styles.roleOptions}>
                <legend className={styles.label}>Роль по приглашению</legend>
                {['student', 'manager'].map(value => <label key={value} className={`${styles.roleChoice} ${role === value ? styles.roleSelected : ''}`}>
                  <input type="radio" name="invite-role" value={value} checked={role === value} onChange={() => setRole(value)} />
                  <span><strong>{roleLabel(value)}</strong><small>{value === 'student' ? 'Участник группы' : 'Управление группой'}</small></span>
                </label>)}
              </fieldset>
              <label htmlFor="invite-limit" className={styles.label}>Максимальное количество вступлений</label>
              <input id="invite-limit" type="number" className={styles.input} min={1} step={1} max={Number.MAX_SAFE_INTEGER} required value={maxUses} disabled={busy} onChange={e => setMaxUses(e.target.value)} />
              <button className={styles.primaryButton} disabled={busy}>Сгенерировать ссылку</button>
            </form>
            <div className={styles.inviteResults}>
              <h3>Активные приглашения</h3>
              <p className={styles.muted}>Ссылка автоматически удаляется после исчерпания лимита вступлений.</p>
              {!invites.length && <p className={styles.muted}>Нет активных приглашений.</p>}
              {invites.map(item => <div className={styles.inviteResult} key={item.id}>
                <div className={styles.inviteMeta}>
                  <span className={item.role === 'manager' ? styles.managerTag : styles.studentTag}>{roleLabel(item.role)}</span>
                  <span className={styles.memberCount}>Лимит: {item.maxUses}</span>
                </div>
                <div className={styles.copyRow}>
                  <input aria-label="Ссылка приглашения" className={styles.input} value={item.link} readOnly onFocus={e => e.currentTarget.select()} />
                  <button type="button" className={styles.secondaryButton} onClick={() => copyLink(item.link)}>Копировать</button>
                </div>
                <button type="button" className={styles.dangerButton} disabled={busy} onClick={() => ask(async () => {
                  await groupsService.removeInvite(user, groupId, item.id); setInvites(await groupsService.listInvites(user, groupId));
                }, 'Удалить приглашение?', 'По этой ссылке больше нельзя будет вступить в группу. Уже вступившие участники останутся.', true)}>Удалить ссылку</button>
              </div>)}
            </div>
          </div>
        </section>
        <section className={styles.panel}>
          <div className={styles.panelHeader}><h2>Участники <span className={styles.counter}>{members.length}</span></h2></div>
          <div className={styles.memberSearch}><SearchInput value={query} onChange={setQuery} placeholder="Найти участника" /></div>
          <div className={styles.memberList}>
            {!visibleMembers.length && <p className={styles.muted}>Участники не найдены.</p>}
            {visibleMembers.map(member => <div className={styles.memberRow} key={member.id}>
              <span className={styles.memberAvatar} aria-hidden="true">{(member.name || 'У')[0].toUpperCase()}</span>
              <div className={styles.memberDetails}><strong><Link to={`/users/${encodeURIComponent(member.id)}`}>{member.name}</Link></strong></div>
              <span className={member.role === 'manager' ? styles.managerTag : styles.studentTag}>{roleLabel(member.role)}</span>
              {String(member.id) !== String(user.id) && member.role === "student" && <div className={styles.memberActions}>
                <button type="button" className={styles.promotionAction} disabled={busy} onClick={() => askRole(member)}>Сделать Manager</button>
                {member.role === 'student' && <button type="button" className={styles.dangerButton} disabled={busy} onClick={() => ask(async () => {
                  await groupsService.removeMember(user, groupId, member.id); await refreshMembers();
                }, 'Удалить участника?', `Участник «${member.name}» потеряет доступ к группе и её контестам.`, true)}>Удалить</button>}
              </div>}
            </div>)}
          </div>
        </section>
      </div>
      {pending && <dialog ref={dialog} className={styles.confirmDialog} aria-labelledby="group-confirm-title" onCancel={e => { if (busy) e.preventDefault(); else setPending(null); }}>
        <div className={styles.confirmBody}>
          <h2 id="group-confirm-title">{pending.title}</h2><p>{pending.text}</p>
          {confirmError && <p className={styles.error} role="alert">{confirmError}</p>}
          <div className={styles.confirmActions}>
            <button className={styles.secondaryButton} disabled={busy} onClick={() => setPending(null)}>Отмена</button>
            <button className={pending.danger ? styles.dangerButton : styles.primaryButton} disabled={busy} onClick={confirm}>{busy ? 'Выполняем...' : 'Подтвердить'}</button>
          </div>
        </div>
      </dialog>}
    </>}
  </main>;
}
