import { useState } from "react";
import { Link, useLocation, useNavigate, useSearchParams } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";
import { Alert, AuthCard, Button, TextField } from "../ui/index.js";
import styles from "./AuthPages.module.css";

const isEmail = (value) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);

export default function LoginPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const [params] = useSearchParams();
  const { signIn } = useAuth();

  const [form, setForm] = useState({ email: "", password: "" });
  const [errors, setErrors] = useState({});
  const [serverError, setServerError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  function update(field, value) {
    setForm((previous) => ({ ...previous, [field]: value }));
    setErrors((previous) => ({ ...previous, [field]: "" }));
    setServerError("");
  }

  async function handleSubmit(event) {
    event.preventDefault();
    if (submitting) return;

    const nextErrors = {};
    if (!isEmail(form.email.trim())) nextErrors.email = "Введите корректный email.";
    if (!form.password) nextErrors.password = "Введите пароль.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) return;

    setSubmitting(true);
    try {
      await signIn(form.email.trim(), form.password);
      const redirect = location.state?.from;
      navigate(typeof redirect === "string" && redirect.startsWith("/") && !redirect.startsWith("//") ? redirect : "/profile", { replace: true });
    } catch (error) {
      setErrors(Object.fromEntries(Object.entries(error.errors??{}).filter(([key])=>["email","password"].includes(key)).map(([key,value])=>[key,value.join(" • ")])));
      setServerError(error.message || "Не удалось войти. Попробуйте ещё раз.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <main className={styles.stage}>
      <AuthCard title="Вход в AC Stats" footer={<>Нет аккаунта? <Link to="/register">Зарегистрироваться</Link></>}>
        {params.has("confirmed") && <Alert variant="success">Почта подтверждена. Теперь можно войти.</Alert>}
        {serverError && <Alert variant="error">{serverError}</Alert>}
        <form className={styles.form} onSubmit={handleSubmit} noValidate>
          <TextField
            label="Email"
            type="email"
            name="email"
            placeholder="example@mail.ru"
            autoComplete="username"
            autoFocus
            required
            value={form.email}
            onChange={(event) => update("email", event.target.value)}
            error={errors.email}
          />
          <TextField
            label="Пароль"
            type="password"
            name="password"
            placeholder="Введите пароль"
            autoComplete="current-password"
            showPasswordToggle
            required
            value={form.password}
            onChange={(event) => update("password", event.target.value)}
            error={errors.password}
          />
          <Button type="submit" loading={submitting} fullWidth>Войти</Button>
        </form>
      </AuthCard>
    </main>
  );
}
