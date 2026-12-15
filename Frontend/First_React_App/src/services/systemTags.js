import {tagsApi} from '../api/tagsApi.js';
export function fixedTags(values){return [...new Set((values??[]).map(x=>String(x).trim()).filter(Boolean))].slice(0,10);}
export async function tagIds(names){const tags=await tagsApi.list();return fixedTags(names).map(name=>{const tag=tags.find(t=>t.name===name);if(!tag)throw new Error(`Тег не найден: ${name}`);return tag.id;});}
