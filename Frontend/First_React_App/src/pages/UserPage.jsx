import {useEffect,useState} from 'react';
import {useParams,Link} from 'react-router';
import {authApi} from '../api/authApi.js';
import {getRole} from '../utils/profile.js';
import styles from './ProfilePage.module.css';
export default function UserPage(){const {id}=useParams();return <UserDetails key={id} id={id}/>;}
function UserDetails({id}){const [user,setUser]=useState(null),[error,setError]=useState('');useEffect(()=>{let active=true;authApi.user(id).then(x=>{if(active)setUser(x);}).catch(e=>{if(active)setError(e.message);});return()=>{active=false;};},[id]);return <main className={styles.page}><Link to="/groups" className={styles.backLink}>Мои группы</Link><section className={styles.panel}><div className={styles.panelHeading}><h2>Пользователь</h2></div>{error?<p role="alert">{error}</p>:user?<dl className={styles.infoList}>{[["ФИО",user.name],["Организация",user.organization],["Статус",getRole(user)]].map(([label,value])=><div key={label} className={styles.infoRow}><dt>{label}</dt><dd>{value||'Не указано'}</dd></div>)}</dl>:<p>Загрузка...</p>}</section></main>;}
