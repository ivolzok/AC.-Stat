import {apiRequest} from './http.js';
const base='/api/v1/pools', path=id=>`${base}/${encodeURIComponent(id)}`;
export const poolsApi={list:()=>apiRequest(base),detail:id=>apiRequest(path(id)),create:body=>apiRequest(base,{method:'POST',body}),update:(id,body)=>apiRequest(path(id),{method:'PUT',body}),remove:id=>apiRequest(path(id),{method:'DELETE'})};
