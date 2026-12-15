import {apiRequest} from './http.js';
const base='/api/v1', part=encodeURIComponent;
export const problemsApi={systemList:()=>apiRequest(`${base}/problems`),systemDetail:id=>apiRequest(`${base}/problems/${part(id)}`),createAndFork:body=>apiRequest(`${base}/problems`,{method:'POST',body}),myList:()=>apiRequest(`${base}/my-problems`),myDetail:id=>apiRequest(`${base}/my-problems/${part(id)}`),updateMine:(id,body)=>apiRequest(`${base}/my-problems/${part(id)}`,{method:'PUT',body}),removeMine:id=>apiRequest(`${base}/my-problems/${part(id)}`,{method:'DELETE'})};
