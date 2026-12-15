export function platformLabel(value) {
  return value === "timus" ? "Timus" : value === "acmp" ? "ACMP" : value || "—";
}
export function safeSourceUrl(value) {
  try { const url = new URL(value); return ["https:", "http:"].includes(url.protocol) ? url.href : ""; }
  catch { return ""; }
}

export function externalNumber(platform, link) {
  try {
    const url = new URL(link);
    const value = platform === 'timus' ? url.searchParams.get('num') : platform === 'acmp' ? url.searchParams.get('id_task') : null;
    return value && /^\d+$/.test(value) ? value : '';
  } catch { return ''; }
}
