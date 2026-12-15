import { useEffect, useState } from "react";
import { Link, useNavigate, useLocation } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { groupsService, roleLabel } from "../services/groupsService.js";
import { initialInvitationLink } from "../services/groupLogic.js";
import styles from "./GroupsPage.module.css";

export default function JoinGroupPage() {
  const location = useLocation();
  const inviteParam = initialInvitationLink(location, window.location.href);
  return <JoinForm key={inviteParam} inviteParam={inviteParam} />;
}

function JoinForm({ inviteParam }) {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [invitation, setInvitation] = useState(inviteParam);
  const [preview, setPreview] = useState(null);
  const [busy, setBusy] = useState(Boolean(inviteParam));
  const [error, setError] = useState("");

  useEffect(() => {
    if (!inviteParam) return;
    let active = true;
    groupsService.resolveInvite(user, inviteParam)
      .then((info) => { if (active) { setPreview(info); setError(""); } })
      .catch((err) => { if (active) setError(err.message || "Не удалось проверить приглашение."); })
      .finally(() => { if (active) setBusy(false); });
    return () => { active = false; };
  }, [inviteParam, user]);

  async function check(event) {
    event.preventDefault();
    setBusy(true); setError(""); setPreview(null);
    try { setPreview(await groupsService.resolveInvite(user, invitation)); }
    catch (err) { setError(err.message || "Не удалось проверить приглашение."); }
    finally { setBusy(false); }
  }

  async function join() {
    if (!preview || busy) return;
    setBusy(true); setError("");
    try { await groupsService.join(user, invitation); navigate(`/groups/${encodeURIComponent(preview.id)}`, { replace: true }); }
    catch (err) { setError(err.message || "Не удалось вступить в группу."); }
    finally { setBusy(false); }
  }

  return (
    <main className={styles.page}>
      <Link to="/groups" className={styles.backLink}>Мои группы</Link>
      <div className={styles.joinPageCard}>
        <div className={styles.panelHeader}><h1>Вступление в группу</h1></div>
        <div className={styles.panelBody}>
          <p className={styles.muted}>Вставьте ссылку от преподавателя. После проверки вы увидите группу и роль, которую получите.</p>
          <form onSubmit={check} className={styles.checkForm}>
            <label htmlFor="invite-link" className={styles.label}>Ссылка приглашения</label>
            <input id="invite-link" className={styles.input} value={invitation} disabled={busy} onChange={(event) => { setInvitation(event.target.value); setPreview(null); setError(""); }} placeholder="https://.../groups/join?invitation=..." required />
            <button type="submit" disabled={busy} className={styles.secondaryButton}>{busy ? "Проверяем..." : "Проверить ссылку"}</button>
          </form>
          {error && <p className={styles.error} role="alert">{error}</p>}
          {preview && (
            <div className={styles.previewCard}>
              <span className={styles.previewCaption}>Приглашение в группу</span>
              <strong>{preview.name}</strong>
              {preview.description && <p>{preview.description}</p>}
              {preview.memberCount !== null && <p>Участников: {preview.memberCount}</p>}
              <div className={styles.previewFooter}>
                <span className={preview.role === "manager" ? styles.managerTag : styles.studentTag}>Роль: {preview.role ? roleLabel(preview.role) : "будет определена сервером"}</span>
                <button type="button" className={styles.primaryButton} disabled={busy} onClick={join}>{busy ? "Вступаем..." : "Присоединиться"}</button>
              </div>
            </div>
          )}

        </div>
      </div>
    </main>
  );
}
