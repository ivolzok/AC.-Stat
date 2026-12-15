import { useState } from "react";
import { Link, useLocation, useSearchParams } from "react-router";
import { authApi } from "../api/authApi.js";
import { Alert, AuthCard, Button, TextField } from "../ui/index.js";
import styles from "./AuthPages.module.css";

export default function VerifyEmailPage() {
  const [params] = useSearchParams();
  const location = useLocation();
  const [email, setEmail] = useState(params.get("email") || "");
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState(location.state?.notice || "");
  const [submitting, setSubmitting] = useState(false);
  const [confirmed, setConfirmed] = useState(false);

  async function handleSubmit(event) {
    event.preventDefault();
    if (submitting) return;
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim()) || !password || !/^\d+$/.test(code)) {
      setError("Введите корректный email, пароль регистрации и числовой код из письма.");
      return;
    }
    setSubmitting(true);
    setError("");
    try {
      await authApi.verifyEmail(email.trim(), password, code);
      setConfirmed(true);
      setPassword("");
      setNotice("");
    } catch (err) {
      setError(err.message || "Код не подошёл. Проверьте его и повторите попытку.");
    } finally {
      setSubmitting(false);
    }
  }

  async function handleResend() {
    if (submitting) return;
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) {
      setError("Сначала укажите корректный email.");
      return;
    }
    setSubmitting(true);
    setError("");
    setNotice("");
    try {
      await authApi.sendConfirmation(email.trim());
      setNotice("Новый код отправлен. Проверьте почту.");
    } catch (err) {
      setError(err.message || "Не удалось отправить код.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <main className={styles.stage}>
      <AuthCard
        title={confirmed ? "Почта подтверждена" : "Подтверждение почты"}
        footer={confirmed ? <Link to="/login?confirmed=1">Перейти ко входу</Link> : <Link to="/register">Исправить данные регистрации</Link>}
      >
        {confirmed ? (
          <Alert variant="success">Адрес подтверждён. Войдите в AC Stats, чтобы указать ФИО и при необходимости изменить тип аккаунта в профиле.</Alert>
        ) : (
          <>
            <p className={styles.formDescription}>
              Введите код, который мы отправили на <strong>{email || "вашу почту"}</strong>.
            </p>
            {notice && <Alert variant="warning">{notice}</Alert>}
            {error && <Alert variant="error">{error}</Alert>}
            <form className={styles.form} onSubmit={handleSubmit} noValidate>
              {!params.get("email") && (
                <TextField
                  label="Email"
                  type="email"
                  autoComplete="email"
                  placeholder="example@mail.ru"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  required
                />
              )}
              <TextField label="Пароль регистрации" type="password" autoComplete="current-password" value={password} onChange={event => setPassword(event.target.value)} required showPasswordToggle />
              <TextField
                label="Код из письма"
                type="text"
                inputMode="numeric"
                autoComplete="one-time-code"
                placeholder="Введите код"
                value={code}
                onChange={(event) => setCode(event.target.value.replace(/\D/g, "").slice(0, 12))}
                required
              />
              <Button type="submit" loading={submitting} fullWidth>Подтвердить почту</Button>
            </form>
            <div className={styles.resend}>
              <span>Не пришло письмо?</span>
              <button type="button" onClick={handleResend} disabled={submitting}>Отправить повторно</button>
            </div>
          </>
        )}
      </AuthCard>
    </main>
  );
}
