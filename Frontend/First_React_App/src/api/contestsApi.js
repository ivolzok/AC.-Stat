import {apiRequest} from './http.js';
const base=g=>`/api/v1/groups/${encodeURIComponent(g)}/contests`,path=(g,c)=>`${base(g)}/${encodeURIComponent(c)}`;
export const contestsApi={list:g=>apiRequest(base(g)),detail:(g,c)=>apiRequest(path(g,c)),task:(g,c,t)=>apiRequest(`${path(g,c)}/problems/${encodeURIComponent(t)}`),create:(g,body)=>apiRequest(base(g),{method:'POST',body}),update:(g,c,body)=>apiRequest(path(g,c),{method:'PUT',body}),remove:(g,c)=>apiRequest(path(g,c),{method:'DELETE'})};
