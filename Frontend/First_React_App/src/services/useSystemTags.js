import {useEffect,useState} from 'react';
import {tagsApi} from '../api/tagsApi.js';
export function useSystemTags(){const [tags,setTags]=useState([]),[tagError,setError]=useState(''),[tagsLoading,setLoading]=useState(true);useEffect(()=>{let active=true;tagsApi.list().then(rows=>{if(active)setTags(rows.map(t=>t.name));}).catch(e=>{if(active)setError(e.message);}).finally(()=>{if(active)setLoading(false);});return ()=>{active=false;};},[]);return {systemTags:tags,tagError,tagsLoading};}
