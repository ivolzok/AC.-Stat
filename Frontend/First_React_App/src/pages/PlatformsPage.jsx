import { useEffect, useState } from "react";
import { Link } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { externalPlatformUrl, normalizePlatforms } from "../utils/profile.js";
import { Alert, Button, SelectField, TextField } from "../ui/index.js";
import styles from "./ProfilePage.module.css";

const options = [{ value: "timus", label: "Timus" }, { value: "acmp", label: "ACMP" }];

export default function PlatformsPage() {
  const { getTestingAccounts, saveTestingAccount } = useAuth();
  const [accounts, setAccounts] = useState([]);
  const [platform, setPlatform] = useState("timus");
  const [link, setLink] = useState("");
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  useEffect(() => {
    let active = true;
    getTestingAccounts()
      .then((result) => { if (active) setAccounts(normalizePlatforms(result)); })
      .catch((err) => { if (active) setError(err.message || "Не удалось загрузить аккаунты."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [getTestingAccounts]);

  async function submit(event) {
    event.preventDefault();
    if (busy) return;
    const validUrl = externalPlatformUrl(link.trim());
    if (!validUrl) { setError("Укажите корректную ссылку вида https://..."); return; }
    setBusy(true);
    setError("");
    setMessage("");
    try {
      await saveTestingAccount(platform, validUrl);
      const updated = await getTestingAccounts();
      setAccounts(normalizePlatforms(updated));
      setLink("");
      setMessage("Аккаунт успешно привязан.");
    } catch (err) {
      setError(err.message || "Не удалось привязать аккаунт.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className={styles.page}>
      <div className={styles.editHeading}>
        <h1>Timus и ACMP</h1>
        <Link to="/profile" className={styles.backLink}>Вернуться в профиль</Link>
      </div>
      <section className={styles.panel}>
        <div className={styles.panelHeading}><h2>Привязанные аккаунты</h2></div>
        <div className={styles.formPanel}>
          {loading && <p className={styles.formIntro}>Загружаем сведения...</p>}
          {!loading && accounts.length === 0 && <p className={styles.formIntro}>Пока нет привязанных аккаунтов. Добавьте Timus или ACMP ниже.</p>}
          {accounts.length > 0 && (
            <div className={styles.connectedList}>
              {accounts.map((account, index) => {
                const href = externalPlatformUrl(account.link || account.url);
                return (
                  <div className={styles.connectedLink} key={`${account.platform}-${index}`}>
                    <strong>{account.platform?.toLowerCase() === "acmp" ? "ACMP" : "Timus"}</strong>
                    {href ? <a href={href} target="_blank" rel="noopener noreferrer">{href}</a> : <span>Ссылка недоступна</span>}
                  </div>
                );
              })}
            </div>
          )}
        </div>
      </section>
      <section className={styles.panel} style={{ marginTop: 18 }}>
        <div className={styles.panelHeading}><h2>Добавить или обновить ссылку</h2></div>
        <div className={styles.formPanel}>
          <form className={styles.formLayout} onSubmit={submit}>
            {error && <Alert variant="error">{error}</Alert>}
            {message && <Alert variant="success">{message}</Alert>}
            <SelectField label="Площадка" options={options} value={platform} onChange={(event) => setPlatform(event.target.value)} />
            <TextField label="Ссылка на ваш профиль" type="url" value={link} onChange={(event) => setLink(event.target.value)} placeholder="https://..." required />
            <div className={styles.formActions}>
              <Button type="submit" loading={busy}>Сохранить ссылку</Button>
              <Link to="/profile" className={styles.secondaryAction}>Отмена</Link>
            </div>
          </form>
        </div>
      </section>
    </main>
  );
}
