import {test} from 'node:test';
import assert from 'node:assert/strict';
import {emptyFilters,filterCatalog,toggleFilter} from '../src/services/catalogFilters.js';
import {parseStatement} from '../src/services/statementParser.js';
import {normalizeScoreboard,totalPoints,displayResult,cellPresentation} from '../src/services/scoreboardLogic.js';

const tasks=[
 {id:'1',title:'A+B',number:'1000',platform:'timus',difficulty:2,tags:['Математика','Графы']},
 {id:'2',title:'Графы',number:'10',platform:'acmp',difficulty:0,tags:['Графы']},
 {id:'3',title:'Строки',number:'12',platform:'timus',difficulty:149,tags:['Строки']},
];
const ids=items=>items.map(x=>x.id);
test('task search matches title, external number or tag case-insensitively',()=>{
 for(const [query,expected] of [['  a+b ',['1']],['1000',['1']],['гРаФы',['1','2']],['unknown',[]]]) assert.deepEqual(ids(filterCatalog(tasks,{...emptyFilters(),query})),expected);
});
test('required tags are AND, included sites OR; exclusions take precedence',()=>{
 assert.deepEqual(ids(filterCatalog(tasks,{...emptyFilters(),includeTags:['Математика','Графы']})),['1']);
 assert.deepEqual(ids(filterCatalog(tasks,{...emptyFilters(),includeSites:['timus','acmp'],excludeTags:['Графы']})),['3']);
 assert.deepEqual(ids(filterCatalog(tasks,{...emptyFilters(),excludeSites:['timus']})),['2']);
 const f=toggleFilter({...emptyFilters(),excludeTags:['Графы']},'includeTags','excludeTags','Графы');
 assert.deepEqual(f.includeTags,['Графы']);assert.deepEqual(f.excludeTags,[]);
 assert.deepEqual(toggleFilter(f,'includeTags','excludeTags','Графы').includeTags,[]);
});
test('difficulty boundaries include zero, sorting does not mutate server list',()=>{
 assert.deepEqual(ids(filterCatalog(tasks,{...emptyFilters(),min:'0',max:'0'})),['2']);
 assert.deepEqual(ids(filterCatalog(tasks,{...emptyFilters(),sort:'rate-desc'})),['3','1','2']);
 assert.deepEqual(ids(filterCatalog(tasks,{...emptyFilters(),sort:'rate-asc'})),['2','1','3']);
 assert.deepEqual(ids(tasks),['1','2','3']);
});
test('pool search and tags, name and task count sorting work on summaries',()=>{
 const pools=[{id:'p1',name:'База',description:'олимпиада',tags:['Графы'],taskCount:10},{id:'p2',name:'Азы',description:'',tags:['Математика'],taskCount:2},{id:'p3',name:'Пустой',description:'',tags:[],taskCount:0}];
 assert.deepEqual(ids(filterCatalog(pools,{...emptyFilters(),query:'олимпиада'},'pool')),['p1']);
 assert.deepEqual(ids(filterCatalog(pools,{...emptyFilters(),includeTags:['Графы']},'pool')),['p1']);
 assert.deepEqual(ids(filterCatalog(pools,{...emptyFilters(),excludeTags:['Графы']},'pool')),['p2','p3']);
 assert.deepEqual(ids(filterCatalog(pools,{...emptyFilters(),sort:'tags'},'pool')),['p3','p1','p2']);
 assert.deepEqual(ids(filterCatalog(pools,{...emptyFilters(),sort:'count-asc'},'pool')),['p3','p2','p1']);
});
test('ACSTATS3 decodes every field and multiple examples as in C# serializer',()=>{
 const raw='ACSTATS3|~ACSTATS~|1 s|~ACSTATS~|64 MB|~ACSTATS~|Условие\nстрока|~ACSTATS~|in|~ACSTATS~|out|~ACSTATS~|1\n2|~IO~|3|~EXAMPLE~|4|~IO~|5|~ACSTATS~|explanation|~ACSTATS~|notes';
 assert.deepEqual(parseStatement(raw),{kind:'structured',timeLimit:'1 s',memoryLimit:'64 MB',statement:'Условие\nстрока',input:'in',output:'out',examples:[{input:'1\n2',output:'3'},{input:'4',output:'5'}],explanation:'explanation',notes:'notes'});
});
test('ACSTATS3 empty fields, single example, malformed and legacy plain text',()=>{
 const encode=fields=>['ACSTATS3',...fields].join('|~ACSTATS~|');
 const empty=parseStatement(encode(Array(8).fill('')));assert.equal(empty.kind,'structured');assert.deepEqual(empty.examples,[]);
 const single=parseStatement(encode(['1 сек.','16 Мб','Требуется сложить два целых числа','Ввод','Вывод','2 3|~IO~|5','','']));assert.deepEqual(single.examples,[{input:'2 3',output:'5'}]);
 assert.equal(parseStatement(encode(['','','','','','broken','',''])).kind,'invalid');
 assert.equal(parseStatement('ACSTATS3|~ACSTATS~|x').kind,'invalid');
 assert.equal(parseStatement('ACSTATS2|~ACSTATS~|x').kind,'unsupported');
 assert.deepEqual(parseStatement('<script>alert(1)</script>'),{kind:'plain',statement:'<script>alert(1)</script>'});
});
test('only in-contest successes contribute points, outside successes remain visible and filterable',()=>{
 const problems=[1,2,3,4].map(id=>({id,letter:String.fromCharCode(64+id),problem:{name:'A',site:'acmp'},points:id*10}));
 const results=[{contestProblemId:1,status:'success',attempts:1,solvedAtContest:true},{contestProblemId:2,status:'success',attempts:2,solvedAtContest:false},{contestProblemId:3,status:'failure',attempts:3,solvedAtContest:false}].map(r=>({...r,contestId:5}));
 const board=normalizeScoreboard({contests:[{id:5,name:'Контест',problems}],students:[{id:42,name:'Студент',results}]});
 assert.equal(totalPoints(board,42),10);
 assert.equal(cellPresentation(board.results[0]).kind,'solved');
 assert.equal(cellPresentation(board.results[1]).text,'+1');assert.equal(cellPresentation(board.results[1]).kind,'upsolved');
 assert.equal(displayResult(board.results[1],{includeAfter:false}),null);
 assert.equal(cellPresentation(board.results[2]).text,'-');assert.equal(cellPresentation(null).text,'');
});
