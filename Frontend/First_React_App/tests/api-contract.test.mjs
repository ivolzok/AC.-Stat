import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { authApi } from '../src/api/authApi.js';
import { groupsApi } from '../src/api/groupsApi.js';
import { problemsApi } from '../src/api/problemsApi.js';
import { poolsApi } from '../src/api/poolsApi.js';
import { contestsApi } from '../src/api/contestsApi.js';
import { tagsApi } from '../src/api/tagsApi.js';
import { scoreboardApi } from '../src/api/scoreboardApi.js';
import { apiRequest, getAccessToken, setAccessToken } from '../src/api/http.js';
import { groupsService } from '../src/services/groupsService.js';
import { initialInvitationLink } from '../src/services/groupLogic.js';
import { problemsService } from '../src/services/problemsService.js';
import { poolsService } from '../src/services/poolsService.js';
import { contestsService } from '../src/services/contestsService.js';
import { scoreboardService } from '../src/services/scoreboardService.js';
import { cellKey, cellPresentation, totalPoints, displayResult, normalizeScoreboard } from '../src/services/scoreboardLogic.js';
import { readPoints } from '../src/services/contestsLogic.js';
import { clearBrowserSession } from '../src/auth/sessionCleanup.js';
import { preparePoolDraft, savePoolDraft, readPoolDraft } from '../src/services/poolDrafts.js';
import { upcomingContests } from '../src/services/contestsView.js';

function storage() {
  const data = new Map();
  return { get length() { return data.size; }, key: i => [...data.keys()][i], getItem: k => data.get(k) ?? null, setItem: (k,v) => data.set(k,String(v)), removeItem: k => data.delete(k) };
}
let calls, responses;
const teacher = { id: 42, status: 'teacher' }, student = { id: 43, status: 'student' };
const tags = [{id:1,name:'bfs'},{id:12,name:'Графы'}];
const metadata = { name:'Контест',description:'',startsAt:'2026-12-10T12:00:00.000Z',endsAt:'2026-12-10T14:00:00.000Z' };
const system = { id:10,name:'A+B',site:'timus',link:'https://acm.timus.ru/problem.aspx?space=1&num=1000',rate:42,tags:['bfs'],statement:'Условие',isForked:true };
const mine = { id:52,problem:{id:10,name:'A+B',site:'timus'},rate:344,tags:['Графы'] };
const task = { id:15,letter:'A',problem:system,rate:344,tags:['Графы'],points:10 };
const group = { id:7,name:'Группа',description:'',role:'manager',userCount:3 };
const rawBoard = {summary:{studentsCount:2,contestsCount:1,problemsCount:1},contests:[{id:2,name:'Контест',problems:[task]}],students:[{id:43,name:'Студент',results:[{contestId:2,contestProblemId:15,status:'success',attempts:3,solvedAtContest:false}]},{id:44,name:'Другой',results:[{contestId:2,contestProblemId:15,status:'failure',attempts:1,solvedAtContest:false}]}]};
beforeEach(()=>{
  globalThis.sessionStorage=storage(); globalThis.localStorage=storage();
  globalThis.window=new EventTarget(); window.location={origin:'https://acstats.example'};
  calls=[]; responses=[];
  globalThis.fetch=async(path,options)=>{
    calls.push({path,method:options.method??'GET',body:options.body===undefined?undefined:JSON.parse(options.body),headers:options.headers});
    const reply=responses.shift()??{data:{message:'OK'},status:200};
    return new Response(JSON.stringify(reply.data),{status:reply.status,headers:{'Content-Type':'application/json'}});
  };
});
const reply=(data,status=200)=>responses.push({data,status});
function sent(path,method='GET',body){const actual=calls.at(-1);assert.equal(actual.path,path);assert.equal(actual.method,method);assert.deepEqual(actual.body,body);}

const A='/api/v1/auth', G='/api/v1/groups', P='/api/v1/problems', M='/api/v1/my-problems', L='/api/v1/pools', C=G+'/7/contests', T='/api/v1/tags';
// Every documented route; these are transport contract tests, not live API calls.
const cases=[
 ['GET me',()=>authApi.me(),A+'/me'],
 ['POST registration',()=>authApi.register({email:'a@example.test',password:'abcdefgh',status:'teacher'}),A+'/register','POST',{email:'a@example.test',password:'abcdefgh'}],
 ['POST send code',()=>authApi.sendConfirmation('a@example.test'),A+'/register/confirmation','POST',{email:'a@example.test'}],
 ['POST verify code',()=>authApi.verifyEmail('a@example.test','abcdefgh','1234567'),A+'/register/confirmation-code','POST',{email:'a@example.test',password:'abcdefgh',code:1234567}],
 ['POST login',()=>authApi.login('a@example.test','abcdefgh'),A+'/login','POST',{email:'a@example.test',password:'abcdefgh'}],
 ['POST logout',()=>authApi.logout(),A+'/logout','POST'],
 ['PUT profile',()=>authApi.updateProfile({name:'Иван',organization:'УрФУ',status:'student'}),A+'/me','PUT',{name:'Иван',organization:'УрФУ',status:'student'}],
 ['GET accounts',()=>authApi.testingAccounts(),A+'/me/testing-accounts'],
 ['PUT account',()=>authApi.linkTestingAccount('timus','https://acm.timus.ru/author.aspx?id=1'),A+'/me/testing-accounts','PUT',{platform:'timus',link:'https://acm.timus.ru/author.aspx?id=1'}],
 ['GET user',()=>authApi.user(42),'/api/v1/users/42'],
 ['GET groups',()=>groupsApi.list(),G],
 ['POST group',()=>groupsApi.create({name:'Группа',description:''}),G,'POST',{name:'Группа',description:''}],
 ['GET group',()=>groupsApi.detail(7),G+'/7'],
 ['PUT group',()=>groupsApi.update(7,{name:'Группа',description:''}),G+'/7','PUT',{name:'Группа',description:''}],
 ['DELETE group',()=>groupsApi.remove(7),G+'/7','DELETE'],
 ['GET members',()=>groupsApi.members(7),G+'/7/members'],
 ['DELETE member',()=>groupsApi.removeMember(7,43),G+'/7/members/43','DELETE'],
 ['PUT member',()=>groupsApi.changeMemberRole(7,43,'manager'),G+'/7/members/43','PUT',{role:'manager'}],
 ['GET invites',()=>groupsApi.listInvites(7),G+'/7/invites'],
 ['POST invite',()=>groupsApi.createInvite(7,'manager',20),G+'/7/invites','POST',{role:'manager',maxUses:20}],
 ['DELETE invite',()=>groupsApi.removeInvite(7,8),G+'/7/invites/8','DELETE'],
 ['POST resolve',()=>groupsApi.resolveInvite('some_link'),G+'/invites/resolve','POST',{link:'some_link'}],
 ['POST join',()=>groupsApi.join('some_link'),G+'/invites/join','POST',{link:'some_link'}],
 ['GET results',()=>scoreboardApi.get(7),G+'/7/results'],
 ['GET problems',()=>problemsApi.systemList({query:'x'}),P],
 ['GET problem',()=>problemsApi.systemDetail(10),P+'/10'],
 ['POST problem',()=>problemsApi.createAndFork({link:system.link,tagsId:[1],rate:344}),P,'POST',{link:system.link,tagsId:[1],rate:344}],
 ['GET my problems',()=>problemsApi.myList(),M],
 ['GET my problem',()=>problemsApi.myDetail(52),M+'/52'],
 ['PUT my problem',()=>problemsApi.updateMine(52,{tagsId:[12],rate:100}),M+'/52','PUT',{tagsId:[12],rate:100}],
 ['DELETE my problem',()=>problemsApi.removeMine(52),M+'/52','DELETE'],
 ['GET pools',()=>poolsApi.list(),L],
 ['POST pool',()=>poolsApi.create({name:'Пул',description:'',tagsId:[1],myProblemsId:[52]}),L,'POST',{name:'Пул',description:'',tagsId:[1],myProblemsId:[52]}],
 ['GET pool',()=>poolsApi.detail(9),L+'/9'],
 ['PUT pool',()=>poolsApi.update(9,{name:'Пул',description:'',tagsId:[],myProblemsId:[52]}),L+'/9','PUT',{name:'Пул',description:'',tagsId:[],myProblemsId:[52]}],
 ['DELETE pool',()=>poolsApi.remove(9),L+'/9','DELETE'],
 ['GET contests',()=>contestsApi.list(7),C],
 ['POST contest',()=>contestsApi.create(7,{...metadata,pool:{id:9,problems:[{myProblemId:52,points:10}]}}),C,'POST',{...metadata,pool:{id:9,problems:[{myProblemId:52,points:10}]}}],
 ['GET contest',()=>contestsApi.detail(7,2),C+'/2'],
 ['GET contest task',()=>contestsApi.task(7,2,15),C+'/2/problems/15'],
 ['PUT contest',()=>contestsApi.update(7,2,metadata),C+'/2','PUT',metadata],
 ['DELETE contest',()=>contestsApi.remove(7,2),C+'/2','DELETE'],
 ['GET tags',()=>tagsApi.list(),T],
 ['GET tag',()=>tagsApi.detail(1),T+'/1'],
];
for(const [name,call,path,method,body] of cases) test(name,async()=>{setAccessToken('jwt');await call();sent(path,method,body);assert.equal(calls[0].headers.Authorization,'Bearer jwt');});

test('session token and 401 handling; preserve theme only',async()=>{
 setAccessToken('jwt');localStorage.setItem('acstats_theme_v1','dark');sessionStorage.setItem('acstats_pool_draft:x','data');
 let invalidated=false;window.addEventListener('acstats:unauthorized',()=>{invalidated=true;});
 reply({title:'Требуется авторизация',errors:{$:['Требуется авторизация']}},401);
 await assert.rejects(apiRequest(A+'/me'),e=>e.status===401&&e.message==='Требуется авторизация');assert.equal(getAccessToken(),null);assert.equal(invalidated,true);
 clearBrowserSession();assert.equal(sessionStorage.getItem('acstats_pool_draft:x'),null);assert.equal(localStorage.getItem('acstats_theme_v1'),'dark');
});
test('validation errors retain field keys and business message',async()=>{
 reply({title:'Ошибка валидации',errors:{'pool.problems.points':['Формат ввода: целое число от 1 до 100']}},400);
 await assert.rejects(contestsApi.create(7,{}),e=>e.status===400&&e.errors['pool.problems.points'].length===1);
});
test('429 and 503 do not discard token',async()=>{
 setAccessToken('jwt');for(const code of [429,503]){reply({title:'Ошибка',errors:{$:['Повторите позже']}},code);await assert.rejects(apiRequest(A+'/me'),e=>e.status===code);assert.equal(getAccessToken(),'jwt');}
});
test('groups direct response and student-account manager; invite round trip',async()=>{
 reply(group);assert.equal((await groupsService.detail(student,7)).myRole,'manager');
 const link='https://acstats.example/groups/join?invitation='+ 'a'.repeat(64);
 reply([{id:8,role:'manager',link,maxUses:20}]);const [invite]=await groupsService.listInvites(student,7);
 assert.equal(invite.link,link);assert.equal(invite.id,'8');
 reply({role:'manager',group});const preview=await groupsService.resolveInvite(student,invite.link);assert.equal(preview.id,'7');assert.equal(preview.role,'manager');sent(G+'/invites/resolve','POST',{link});
 await groupsService.join(student,invite.link);sent(G+'/invites/join','POST',{link});
 await groupsService.changeMemberRole(student,7,44,'manager');sent(G+'/7/members/44','PUT',{role:'manager'});
});
test('system list preserves API order; personal detail combines two endpoints',async()=>{
 reply([{...system,id:11,name:'Z'},system]);const list=await problemsService.systemList(teacher);assert.deepEqual(list.map(t=>t.id),['11','10']);assert.equal(list[1].number,'1000');
 reply(mine);reply(system);const detail=await problemsService.myDetail(teacher,52);assert.equal(detail.id,'52');assert.equal(detail.systemId,'10');assert.equal(detail.statement,'Условие');assert.equal(detail.difficulty,344);assert.deepEqual(detail.tags,['Графы']);assert.equal(detail.systemDifficulty,42);
});
test('fork uses server dictionary and message-only response',async()=>{
 reply(tags);reply({message:'Задача добавлена'},201);assert.equal(await problemsService.fork(teacher,{sourceUrl:system.link},{tags:['Графы'],rate:0}),null);sent(P,'POST',{link:system.link,tagsId:[12],rate:0});
});
test('pool details normalize myProblem ids, mutations send complete data with order',async()=>{
 reply({id:9,name:'Пул',description:'',tags:['bfs'],myProblems:[mine,{...mine,id:53}]});const pool=await poolsService.detail(teacher,9);assert.deepEqual(pool.taskIds,['52','53']);assert.equal(pool.tasks[0].systemId,'10');
 reply(tags);reply({message:'Пул создан'},201);await poolsService.create(teacher,{name:'Пул',description:'',tags:['bfs'],taskIds:['53','52']});sent(L,'POST',{name:'Пул',description:'',tagsId:[1],myProblemsId:[53,52]});
 reply(tags);await poolsService.update(teacher,9,{name:'Пул',description:'',tags:[],taskIds:['52']});sent(L+'/9','PUT',{name:'Пул',description:'',tagsId:[],myProblemsId:[52]});
 await poolsService.remove(teacher,9);sent(L+'/9','DELETE');
});
test('contest requires integer points and uses myProblemId, no source tasks or assignments on edit',async()=>{
 for(const val of [0,0.5,100.1,-1,'',null])assert.equal(readPoints(val),null);assert.equal(readPoints(1),1);assert.equal(readPoints(100),100);
 reply({message:'Создан'},201);await contestsService.create(teacher,7,{...metadata,poolId:'9',taskIds:['52'],points:{52:'10'}},{id:'9',taskIds:['52']});sent(C,'POST',{...metadata,pool:{id:9,problems:[{myProblemId:52,points:10}]}});
 await assert.rejects(contestsService.create(teacher,7,{...metadata,poolId:'9',taskIds:['52'],points:{52:'1.5'}},{id:'9',taskIds:['52']}));
 await contestsService.update(student,7,2,{...metadata,poolId:'9',points:{52:5}});sent(C+'/2','PUT',metadata);
});
test('upcoming student contest has empty list; dedicated detail uses contest problem id',async()=>{
 reply({id:2,...metadata,problemsCount:1,problems:[]});const detail=await contestsService.detail(student,7,2);assert.deepEqual(detail.tasks,[]);assert.equal(detail.taskCount,1);
 reply(task);const result=await contestsService.task(student,7,2,15);sent(C+'/2/problems/15');assert.equal(result.id,'15');assert.equal(result.statement,'Условие');assert.equal(result.letter,'A');
});
test('scoreboard nested results use contestProblemId, failure and solvedAtContest',async()=>{
 const board=normalizeScoreboard(rawBoard);assert.equal(board.results[0].status,'+2');assert.equal(board.results[0].afterContest,true);assert.equal(board.results[1].status,'-');assert.equal(totalPoints(board,43),0);assert.equal(totalPoints(board,44),0);assert.equal(displayResult(board.results[0],{includeAfter:false}),null);assert.equal(cellPresentation(board.results[0]).kind,'upsolved');assert.equal(cellKey(43,2,15),'["43","2","15"]');
});
test('all group members see the same students, contests and results regardless of account type or group role',async()=>{
 const expected=normalizeScoreboard(rawBoard);
 for(const [viewer,role] of [[teacher,'manager'],[student,'manager'],[teacher,'student'],[student,'student']]){
  reply({...group,role});reply(rawBoard);
  const result=await scoreboardService.load(viewer,7);
  assert.equal(result.group.myRole,role);
  assert.deepEqual(result.board,expected);
  assert.deepEqual(result.board.students.map(s=>s.id),['43','44']);
  sent(G+'/7/results');
 }
});
test('scoreboard does not bypass backend group access restrictions',async()=>{
 reply({...group,role:'student'});
 reply({title:'Нет доступа к этой группе'},403);
 await assert.rejects(scoreboardService.load(student,7),e=>e.status===403);
});
test('draft isolation and task deletion pruning; upcoming contests sorting',()=>{
 savePoolDraft(teacher,9,{name:'Пул',description:'',tags:['bfs'],taskIds:['52','53']});assert.equal(readPoolDraft(student,9),null);assert.deepEqual(preparePoolDraft(readPoolDraft(teacher,9),[mine]).taskIds,['52']);
 const now=Date.parse('2026-12-10T13:00:00Z');assert.deepEqual(upcomingContests([{id:1,startsAt:'2026-12-10T15:00:00Z',endsAt:'2026-12-10T17:00:00Z'},{id:2,...metadata},{id:3,startsAt:'2026-12-09T12:00:00Z',endsAt:'2026-12-09T14:00:00Z'}],now).map(c=>c.id),[2,1]);
});

test('invitation route preserves the full direct URL and pasted link without wrapping or decoding', async()=>{
 const href='https://acstats.example/groups/join?invitation='+ 'b'.repeat(64);
 const direct=initialInvitationLink({search:new URL(href).search,state:null},href);
 assert.equal(direct,href);
 const pasted='http://localhost:5173/groups/join?invitation='+ 'c'.repeat(64);
 assert.equal(initialInvitationLink({search:'',state:{invitationLink:pasted}},'https://acstats.example/groups/join'),pasted);
 assert.equal(initialInvitationLink({search:'',state:null},'https://acstats.example/groups/join'),'');
 for(const link of [direct,pasted]) {
  reply({role:'student',group});await groupsService.resolveInvite(student,link);sent(G+'/invites/resolve','POST',{link});
  await groupsService.join(student,link);sent(G+'/invites/join','POST',{link});
 }
});


test('localhost invite: the API URL is displayed and sent without double wrapping', async()=>{
 window.location={origin:'http://localhost:5173'};
 const link='http://localhost:5173/groups/join?invitation='+ '1a'.repeat(32);
 reply([{id:9,role:'student',link,maxUses:50}]);
 const [invite]=await groupsService.listInvites(teacher,7);
 assert.equal(invite.link,link);
 assert.equal(initialInvitationLink({search:new URL(link).search,state:null},link),link);
 assert.equal(initialInvitationLink({search:'',state:{invitationLink:link}},'http://localhost:5173/groups/join'),link);
 reply({role:'student',group});await groupsService.resolveInvite(student,invite.link);sent(G+'/invites/resolve','POST',{link});
 await groupsService.join(student,invite.link);sent(G+'/invites/join','POST',{link});
});
