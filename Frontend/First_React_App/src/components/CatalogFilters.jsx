import { ChoiceList, SearchInput } from './SearchControls.jsx';
import { emptyFilters, toggleFilter } from '../services/catalogFilters.js';
import { useSystemTags } from '../services/useSystemTags.js';
import styles from './CatalogFilters.module.css';

export default function CatalogFilters({value,onChange,pool=false,items=[]}) {
  const {systemTags,tagError,tagsLoading}=useSystemTags();
  const tags=[...new Set([...systemTags,...items.flatMap(item=>item.tags??[])])];
  const set=(field,v)=>onChange(old=>({...old,[field]:v}));
  const toggle=(field,opposite,id)=>onChange(old=>toggleFilter(old,field,opposite,id));
  const invalidRange=value.min!=='' && value.max!=='' && Number(value.min)>Number(value.max);
  return <aside className={styles.panel} aria-label="Фильтры каталога">
    <div className={styles.heading}><strong>Фильтры</strong><button type="button" onClick={()=>onChange(emptyFilters())}>Сбросить</button></div>
    <SearchInput value={value.query} onChange={v=>set('query',v)} placeholder={pool?'Название, описание или тег':'Название, номер или тег'}/>
    <label className={styles.field}>Сортировка<select value={value.sort} onChange={e=>set('sort',e.target.value)}>
      <option value="default">По умолчанию</option><option value="name">По названию: А–Я</option><option value="name-desc">По названию: Я–А</option><option value="tags">По тегам: А–Я</option>
      {pool?<><option value="count-asc">По числу задач (по возрастанию)</option><option value="count-desc">По числу задач (по убыванию)</option></>:<><option value="rate-asc">По сложности (по возрастанию)</option><option value="rate-desc">По сложности (по убыванию)</option></>}
    </select></label>
    {!pool&&<><section><h3>Площадки</h3><ChoiceList items={[{id:'timus',label:'Timus'},{id:'acmp',label:'ACMP'}]} searchable={false} included={value.includeSites} excluded={value.excludeSites} onInclude={id=>toggle('includeSites','excludeSites',id)} onExclude={id=>toggle('excludeSites','includeSites',id)}/></section>
    <section><h3>Сложность</h3><div className={styles.range}>{[['min','От'],['max','До']].map(([key,label])=><label key={key} className={styles.field}>{label}<input type="number" min="0" max="1000" step="1" placeholder={key==='min'?'0':'1000'} value={value[key]} onChange={e=>set(key,e.target.value)}/></label>)}</div>{invalidRange&&<p role="alert" className={styles.error}>Минимум больше максимума.</p>}</section></>}
    <section><h3>Теги</h3>{tagsLoading&&<p className={styles.note}>Загрузка справочника…</p>}{tagError&&<p className={styles.error} role="alert">Не удалось загрузить справочник. Доступны теги из списка.</p>}<ChoiceList items={tags} included={value.includeTags} excluded={value.excludeTags} onInclude={id=>toggle('includeTags','excludeTags',id)} onExclude={id=>toggle('excludeTags','includeTags',id)} placeholder="Найти тег"/><p className={styles.note}>Все включённые теги обязательны. Исключённые не должны присутствовать.</p></section>
  </aside>;
}
