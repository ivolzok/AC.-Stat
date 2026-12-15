import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { authApi } from "../api/authApi.js";
import { Alert, AuthCard, Button, TextField } from "../ui/index.js";
import styles from "./AuthPages.module.css";

const isEmail = (value) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);

export default function RegisterPage() {
  const navigate = useNavigate();
  const [form, setForm] = useState(() => ({
    email: "",
    password: "",
    repeatPassword: "",
  }));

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
    if (!/^[\s\S]{8,}$/.test(form.password)) nextErrors.password = "Минимум 8 символов.";
    if (!form.repeatPassword) nextErrors.repeatPassword = "Повторите пароль.";
    else if (form.password !== form.repeatPassword) nextErrors.repeatPassword = "Пароли не совпадают.";
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) return;

    setSubmitting(true);
    try {
      const email = form.email.trim();
      await authApi.register({ email, password: form.password });
      let notice = "";
      try {
        await authApi.sendConfirmation(email);
      } catch (error) {
        notice = error.message || "Регистрация начата, но письмо не отправилось. Попробуйте отправить код повторно.";
      }
      navigate(`/confirm-email?email=${encodeURIComponent(email)}`, { state: { notice } });
    } catch (error) {
      setErrors(Object.fromEntries(Object.entries(error.errors??{}).filter(([key])=>["email","password"].includes(key)).map(([key,value])=>[key,value.join(" • ")])));
      if (error.status === 409) {
        setErrors((previous) => ({ ...previous, email: "Этот email уже зарегистрирован." }));
      } else {
        setServerError(error.message || "Не удалось зарегистрироваться.");
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <main className={styles.stage}>
      <AuthCard title="Регистрация в AC Stats" footer={<>Уже есть аккаунт? <Link to="/login">Войти</Link></>}>
        {serverError && <Alert variant="error">{serverError}</Alert>}
        <form className={styles.form} onSubmit={handleSubmit} noValidate>
          <TextField
            label="Email"
            type="email"
            name="email"
            placeholder="example@mail.ru"
            autoComplete="email"
            required
            value={form.email}
            onChange={(event) => update("email", event.target.value)}
            error={errors.email}
          />
          <TextField
            label="Пароль"
            type="password"
            name="password"
            autoComplete="new-password"
            placeholder="Придумайте пароль"
            hint="Не менее 8 символов"
            showPasswordToggle
            required
            value={form.password}
            onChange={(event) => update("password", event.target.value)}
            error={errors.password}
          />
          <TextField
            label="Повторите пароль"
            type="password"
            name="repeatPassword"
            autoComplete="new-password"
            placeholder="Повторите пароль"
            showPasswordToggle
            required
            value={form.repeatPassword}
            onChange={(event) => update("repeatPassword", event.target.value)}
            error={errors.repeatPassword}
          />
          <Button type="submit" loading={submitting} fullWidth>Зарегистрироваться</Button>
        </form>
      </AuthCard>
    </main>
  );
}
