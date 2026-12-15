import { THEME_KEY } from '../styles/theme.js';
export function clearAppStorage(storage) {for(const key of Array.from({length:storage.length},(_,i)=>storage.key(i))) if(key && key!==THEME_KEY && /^acstats[_:-]/i.test(key)) storage.removeItem(key);}
export function clearBrowserSession(){try{clearAppStorage(sessionStorage);}catch{/* unavailable */}try{clearAppStorage(localStorage);}catch{/* unavailable */}}
