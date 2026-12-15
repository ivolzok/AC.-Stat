export const roleNames = {
  student: "Студент",
  teacher: "Преподаватель",
};

export function accountType(user) {
  const raw = String(user?.status || '').toLowerCase();
  if (raw === 'teacher') return 'teacher';
  return raw === 'student' ? 'student' : '';
}

export function isTeacherAccount(user) {
  return accountType(user) === 'teacher';
}

export function getRole(user) {
  return roleNames[accountType(user)] || "Не указан";
}

export function getFullName(user) {
  return (user?.name || user?.fullName || user?.full_name || "").trim();
}

export function getAvatarInitials(user) {
  const title = getFullName(user) || "AC";
  return title.trim().split(/\s+/).slice(0, 2).map((part) => part[0]).join("").toUpperCase() || "AC";
}

export function normalizePlatforms(response) {
  const value = Array.isArray(response) ? response :
    Array.isArray(response?.items) ? response.items :
      Array.isArray(response?.accounts) ? response.accounts : [];
  return value.filter((account) => account && typeof account === "object");
}

export function externalPlatformUrl(link) {
  if (!link) return null;
  try {
    const url = new URL(String(link).includes("://") ? link : `https://${link}`);
    return ["https:", "http:"].includes(url.protocol) ? url.href : null;
  } catch { return null; }
}
