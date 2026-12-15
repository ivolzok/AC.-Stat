export function validateGroup({ name, description }) {
  const cleanName = String(name ?? '').trim();
  const cleanDescription = String(description ?? '').trim();
  if (!cleanName || cleanName.length > 100) throw new Error('Название должно содержать от 1 до 100 символов.');
  if (cleanDescription.length > 1000) throw new Error('Описание не должно превышать 1000 символов.');
  return { name: cleanName, description: cleanDescription };
}

export function validateInviteLimit(value) {
  if (typeof value !== 'number' && (typeof value !== 'string' || !/^\d+$/.test(value.trim()))) {
    throw new Error('Укажите положительное целое количество участников.');
  }
  const limit = Number(value);
  if (!Number.isSafeInteger(limit) || limit < 1) throw new Error('Укажите положительное целое количество участников.');
  return limit;
}

// Pasted links travel in router state; a direct invitation uses the complete URL.
export function initialInvitationLink(location, currentHref) {
  const pasted = location.state?.invitationLink;
  if (typeof pasted === 'string') return pasted;
  return new URLSearchParams(location.search).has('invitation') ? currentHref : '';
}
