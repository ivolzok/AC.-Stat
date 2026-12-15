import {createContext,useCallback,useContext,useEffect,useMemo,useRef,useState} from 'react';
import {authApi} from '../api/authApi.js';
import {getAccessToken,setAccessToken} from '../api/http.js';
import {clearBrowserSession} from './sessionCleanup.js';
const AuthContext=createContext(null);
export function AuthProvider({children}) {
  const [user,setUser]=useState(null), [loading,setLoading]=useState(()=>Boolean(getAccessToken()));
  const version=useRef(0);
  useEffect(()=>{
    const invalidate=()=>{version.current++;clearBrowserSession();setUser(null);setLoading(false);};
    window.addEventListener('acstats:unauthorized',invalidate);
    let active=true; const v=version.current;
    if(getAccessToken()) authApi.me().then(p=>{if(active&&v===version.current)setUser(p);}).catch(()=>{if(active&&v===version.current)setUser(null);}).finally(()=>{if(active&&v===version.current)setLoading(false);});
    return ()=>{active=false;window.removeEventListener('acstats:unauthorized',invalidate);};
  },[]);
  const refreshUser=useCallback(async()=>{const v=version.current;const profile=await authApi.me();if(v!==version.current)throw new Error('Сессия изменилась.');setUser(profile);return profile;},[]);
  const signIn=useCallback(async(email,password)=>{version.current++;setAccessToken(null);const {token}=await authApi.login(email,password);if(!token)throw new Error('Сервер не вернул токен.');setAccessToken(token);try{return await refreshUser();}catch(e){setAccessToken(null);throw e;}finally{setLoading(false);}},[refreshUser]);
  const signOut=useCallback(async()=>{version.current++;try{await authApi.logout();}finally{clearBrowserSession();setAccessToken(null);setUser(null);setLoading(false);}},[]);
  const saveProfile=useCallback(async values=>{await authApi.updateProfile(values);return refreshUser();},[refreshUser]);
  const value=useMemo(()=>({user,loading,signIn,signOut,refreshUser,saveProfile,getTestingAccounts:authApi.testingAccounts,saveTestingAccount:authApi.linkTestingAccount}),[user,loading,signIn,signOut,refreshUser,saveProfile]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(){return useContext(AuthContext);}
