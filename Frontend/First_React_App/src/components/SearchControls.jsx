import { useState } from 'react';
import { orderedChoices } from '../services/searchLogic.js';
import styles from './SearchControls.module.css';

export function SearchInput({ value, onChange, placeholder = 'Поиск', label = placeholder }) {
  return <label className={styles.search}><span aria-hidden="true">⌕</span>
    <input type="search" aria-label={label} placeholder={placeholder} value={value} onChange={e => onChange(e.target.value)} />
  </label>;
}
export function ChoiceList({ items, included = [], excluded = [], onInclude, onExclude, selection = false, searchable = true, placeholder = 'Найти', query, onQuery, disabled = false, max = Infinity, preserveOrder = false }) {
  const [localQuery, setLocalQuery] = useState('');
  const term = query ?? localQuery;
  const options = orderedChoices(items.map(item => typeof item === 'string' ? { id: item, label: item } : item), term, [...included, ...excluded], preserveOrder);
  return <div className={styles.choiceBox}>
    {searchable && <SearchInput value={term} onChange={onQuery ?? setLocalQuery} placeholder={placeholder} />}
    <div className={styles.legend}><span className={styles.green}>+</span> Добавить <span className={styles.red}>−</span> {selection ? 'Убрать' : 'Исключить'}</div>
    <div className={styles.list}>
      {options.map(({ id, label }) => {
        const plus = included.includes(id), minus = excluded.includes(id);
        return <div className={styles.row} key={id}>
          <span className={styles.name}>{label}</span>
          <div className={styles.actions}>
            <button type="button" className={`${styles.choice} ${plus ? styles.included : ''}`} aria-label={`Добавить: ${label}`} aria-pressed={plus} disabled={disabled || selection && (plus || included.length >= max)} onClick={() => onInclude(id)}>+</button>
            <button type="button" className={`${styles.choice} ${minus ? styles.excluded : ''}`} aria-label={`${selection ? 'Убрать' : 'Исключить'}: ${label}`} aria-pressed={selection ? undefined : minus} disabled={disabled || selection && !plus} onClick={() => onExclude(id)}>−</button>
          </div>
        </div>;
      })}
      {!options.length && <p className={styles.empty}>Ничего не найдено</p>}
    </div>
  </div>;
}
