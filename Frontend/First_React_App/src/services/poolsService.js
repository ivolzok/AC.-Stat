import {poolsApi} from '../api/poolsApi.js';
import {normalizeProblem,problemsService} from './problemsService.js';
import {tagIds} from './systemTags.js';
function normalize(raw){const tasks=(raw.myProblems??[]).map(x=>normalizeProblem(x,'my'));return {id:String(raw.id),name:raw.name,description:raw.description,tags:raw.tags??[],tasks,taskIds:tasks.map(t=>t.id),taskCount:raw.tasksCount??tasks.length};}
async function payload(v){return {name:v.name.trim(),description:v.description.trim(),tagsId:await tagIds(v.tags),myProblemsId:v.taskIds.map(Number)};}
export const poolsService={async list(){return (await poolsApi.list()).map(normalize);},async detail(user,id){return normalize(await poolsApi.detail(id));},myProblems:user=>problemsService.myList(user),async create(user,v){await poolsApi.create(await payload(v));return null;},async update(user,id,v){await poolsApi.update(id,await payload(v));return {id:String(id)};},remove:(user,id)=>poolsApi.remove(id)};
