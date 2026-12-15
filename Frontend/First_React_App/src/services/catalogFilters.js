import { matchesSearch } from './searchLogic.js';

export const emptyFilters = () => ({query:'', includeTags:[], excludeTags:[], includeSites:[], excludeSites:[], min:'', max:'', sort:'default'});

export function toggleFilter(filters, field, opposite, value) {
  const selected = filters[field];
  return {...filters, [field]:selected.includes(value) ? selected.filter(x=>x!==value) : [...selected,value], [opposite]:filters[opposite].filter(x=>x!==value)};
}

export function filterCatalog(items, filters, kind='task') {
  const pool = kind === 'pool';
  const rows = items.filter(item => {
    const tags = item.tags ?? [];
    if (![pool ? item.name : item.title, pool ? item.description : item.number, ...tags].some(v=>matchesSearch(v,filters.query))) return false;
    if (!filters.includeTags.every(t=>tags.includes(t)) || filters.excludeTags.some(t=>tags.includes(t))) return false;
    if (pool) return true;
    if (filters.includeSites.length && !filters.includeSites.includes(item.platform) || filters.excludeSites.includes(item.platform)) return false;
    if (filters.min !== '' && (!Number.isFinite(item.difficulty) || item.difficulty < Number(filters.min))) return false;
    if (filters.max !== '' && (!Number.isFinite(item.difficulty) || item.difficulty > Number(filters.max))) return false;
    return true;
  });
  const compareName = (a,b) => String(pool?a.name:a.title).localeCompare(String(pool?b.name:b.title),'ru',{numeric:true});
  const compareTags = (a,b) => [...(a.tags??[])].sort((x,y)=>x.localeCompare(y,'ru')).join(', ').localeCompare([...(b.tags??[])].sort((x,y)=>x.localeCompare(y,'ru')).join(', '),'ru');
  if (filters.sort==='name') rows.sort(compareName);
  if (filters.sort==='name-desc') rows.sort((a,b)=>-compareName(a,b));
  if (filters.sort==='tags') rows.sort((a,b)=>compareTags(a,b)||compareName(a,b));
  if (filters.sort==='rate-asc' || filters.sort==='rate-desc') rows.sort((a,b)=> {
    if (!Number.isFinite(a.difficulty)) return Number.isFinite(b.difficulty)?1:compareName(a,b);
    if (!Number.isFinite(b.difficulty)) return -1;
    return (filters.sort==='rate-asc'?a.difficulty-b.difficulty:b.difficulty-a.difficulty)||compareName(a,b);
  });
  if (filters.sort==='count-asc') rows.sort((a,b)=>a.taskCount-b.taskCount||compareName(a,b));
  if (filters.sort==='count-desc') rows.sort((a,b)=>b.taskCount-a.taskCount||compareName(a,b));
  return rows;
}
