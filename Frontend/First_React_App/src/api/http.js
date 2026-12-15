const TOKEN_KEY = 'acstats_access_token';
export function getAccessToken() { return globalThis.sessionStorage.getItem(TOKEN_KEY); }
export function setAccessToken(token) { if (token) sessionStorage.setItem(TOKEN_KEY, token); else sessionStorage.removeItem(TOKEN_KEY); }
export class ApiError extends Error {
  constructor(message,status=0,details=null) { super(message); this.name='ApiError'; this.status=status; this.details=details; this.errors=details?.errors ?? {}; }
}
export async function apiRequest(path,{body,headers,...options}={}) {
  const token=getAccessToken();
  let response;
  try { response=await fetch(path,{...options,headers:{Accept:'application/json',...(body!==undefined?{'Content-Type':'application/json'}:{}),...(token?{Authorization:`Bearer ${token}`}:{ }),...headers},...(body!==undefined?{body:JSON.stringify(body)}:{})}); }
  catch { throw new ApiError('Не удалось связаться с сервером. Попробуйте позже.'); }
  const text=await response.text(); let data=null;
  if(text) { try { data=JSON.parse(text); } catch { if(response.ok) throw new ApiError('Сервер вернул неожиданный формат ответа.',response.status); } }
  if(!response.ok) {
    if(response.status===401 && token && getAccessToken()===token) { setAccessToken(null); globalThis.window?.dispatchEvent(new Event('acstats:unauthorized')); }
    const messages=Object.values(data?.errors ?? {}).flat().filter(x=>typeof x==='string');
    throw new ApiError(messages.length?messages.join(' • '):data?.title || `Ошибка запроса (HTTP ${response.status}).`,response.status,data);
  }
  return data;
}
