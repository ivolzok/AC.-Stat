import { parseStatement } from '../../services/statementParser.js';
import { safeSourceUrl } from '../../services/problemView.js';
import styles from './ProblemStatement.module.css';

// The server emits plain text, ^ / _ notation and image references; never inject HTML.
function StatementText({text}) {
  const pattern=/\[([^\]\n]*?): (https?:\/\/[^\]\s]+)\]|([\^_])(?:\(([^()\n]+)\)|([\p{L}\p{N}]))/gu;
  const parts=[];
  let offset=0;
  for(const match of text.matchAll(pattern)) {
    parts.push(text.slice(offset,match.index));
    if(match[2]) {
      const url=safeSourceUrl(match[2]);
      parts.push(url?<a key={match.index} href={url} target="_blank" rel="noopener noreferrer" className={styles.imageLink}>{match[1]||'Изображение'}</a>:match[0]);
    } else {
      const Tag=match[3]==='^'?'sup':'sub';
      parts.push(<Tag key={match.index}>{match[4]??match[5]}</Tag>);
    }
    offset=match.index+match[0].length;
  }
  parts.push(text.slice(offset));
  return <div className={styles.text}>{parts}</div>;
}

export default function ProblemStatement({value}) {
  const data=parseStatement(value);
  if(data.kind==='invalid'||data.kind==='unsupported') return <p className={styles.note} role="status">Не удалось разобрать формат условия. Откройте оригинал задачи по ссылке ниже.</p>;
  if(data.kind==='plain') return data.statement?<StatementText text={data.statement}/>:<p className={styles.note}>Условие пока не загружено. Откройте оригинал задачи.</p>;
  const sections=[['Входные данные',data.input],['Выходные данные',data.output]];
  return <div className={styles.statement}>
    {(data.timeLimit||data.memoryLimit)&&<dl className={styles.limits}>
      {data.timeLimit&&<div><dt>Ограничение времени</dt><dd>{data.timeLimit}</dd></div>}
      {data.memoryLimit&&<div><dt>Ограничение памяти</dt><dd>{data.memoryLimit}</dd></div>}
    </dl>}
    {data.statement?<StatementText text={data.statement}/>:<p className={styles.note}>Текст условия отсутствует.</p>}
    {sections.filter(([,text])=>text).map(([title,text])=><section key={title}><h3>{title}</h3><StatementText text={text}/></section>)}
    {data.examples.length>0&&<section><h3>{data.examples.length===1?'Пример':'Примеры'}</h3><div className={styles.examples}>{data.examples.map((example,index)=><div className={styles.example} key={index}>
      <div><h4>Ввод{data.examples.length>1?` ${index+1}`:''}</h4><pre>{example.input}</pre></div>
      <div><h4>Вывод{data.examples.length>1?` ${index+1}`:''}</h4><pre>{example.output}</pre></div>
    </div>)}</div></section>}
    {data.explanation&&<section><h3>Пояснение к примеру</h3><StatementText text={data.explanation}/></section>}
    {data.notes&&<section><h3>Примечания</h3><StatementText text={data.notes}/></section>}
  </div>;
}
