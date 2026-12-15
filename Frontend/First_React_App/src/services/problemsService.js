import {isTeacherAccount} from '../utils/profile.js';
import {problemsApi} from '../api/problemsApi.js';
import {externalNumber} from './problemView.js';
import {tagIds} from './systemTags.js';
export const canManageProblems=isTeacherAccount;
export function normalizeProblem(raw,kind='system'){
 const p=kind==='system'?raw:raw.problem;
 return {id:String(raw.id),systemId:String(p.id),title:p.name,platform:p.site,sourceUrl:p.link??'',number:externalNumber(p.site,p.link),difficulty:raw.rate,systemDifficulty:p.rate??null,tags:raw.tags??[],systemTags:kind==='system'?[]:p.tags??[],statement:p.statement??'',isForked:raw.isForked??false};
}
export const problemsService={
 async systemList(){return (await problemsApi.systemList()).map(x=>normalizeProblem(x));},async systemDetail(user,id){return normalizeProblem(await problemsApi.systemDetail(id));},async myList(){return (await problemsApi.myList()).map(x=>normalizeProblem(x,'my'));},async myDetail(user,id){const x=await problemsApi.myDetail(id);const p=await problemsApi.systemDetail(x.problem.id);return normalizeProblem({...x,problem:p},'my');},
 async fork(user,p,v){return this.addExternal(user,{...v,link:p.sourceUrl});},async addExternal(user,v){await problemsApi.createAndFork({link:v.link,tagsId:await tagIds(v.tags),rate:v.rate});return null;},async updateMine(user,id,v){await problemsApi.updateMine(id,{tagsId:await tagIds(v.tags),rate:v.rate});return this.myDetail(user,id);},removeMine:(user,id)=>problemsApi.removeMine(id),
};
