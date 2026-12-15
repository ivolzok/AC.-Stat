import {apiRequest} from './http.js';
export const tagsApi={list:()=>apiRequest('/api/v1/tags'),detail:id=>apiRequest(`/api/v1/tags/${encodeURIComponent(id)}`)};
