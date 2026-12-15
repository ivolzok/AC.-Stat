import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { getFullName } from "../utils/profile.js";
import { Alert, Button, TextField } from "../ui/index.js";
import styles from "./ProfilePage.module.css";

export default function EditProfilePage() {
  const { user, saveProfile } = useAuth();
  const navigate = useNavigate();
  const [values, setValues] = useState({
    name: getFullName(user),
    organization: user?.organization || "",
    status: user?.status || "student",
  });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(event) {
    event.preventDefault();
    const changes = {name: values.name.trim(), organization: values.organization.trim(), status: values.status};
    setBusy(true);
    setError("");
    try {
      await saveProfile(changes);
      navigate("/profile");
    } catch (err) {
      setError(err.message || "Не удалось сохранить изменения.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className={styles.page}>
      <div className={styles.editHeading}>
        <h1>Редактирование профиля</h1>
        <Link to="/profile" className={styles.backLink}>Вернуться в профиль</Link>
      </div>
      <section className={styles.panel}>
        <div className={styles.panelHeading}><h2>Личные данные</h2></div>
        <div className={styles.formPanel}>
          <form className={styles.formLayout} onSubmit={submit}>
            {error && <Alert variant="error">{error}</Alert>}
            <TextField label="ФИО" name="name" required maxLength={150} autoComplete="name" value={values.name} onChange={(event) => setValues((old) => ({ ...old, name: event.target.value }))} placeholder="Как к вам обращаться" />
            <TextField label="Организация" name="organization" maxLength={150} value={values.organization} onChange={(event) => setValues((old) => ({ ...old, organization: event.target.value }))} placeholder="Учебное заведение или организация" />
            <label>Тип аккаунта <select className={styles.typeSelect} value={values.status} onChange={e=>setValues(old=>({...old,status:e.target.value}))}><option value="student">Студент</option><option value="teacher">Преподаватель</option></select></label>
            <div className={styles.formActions}>
              <Button type="submit" loading={busy}>Сохранить изменения</Button>
              <Link to="/profile" className={styles.secondaryAction}>Отмена</Link>
            </div>
          </form>
        </div>
      </section>
    </main>
  );
}
