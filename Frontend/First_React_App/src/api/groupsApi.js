import {apiRequest} from './http.js';
const base='/api/v1/groups', path=id=>`${base}/${encodeURIComponent(id)}`;
export const groupsApi={
 list:()=>apiRequest(base), create:body=>apiRequest(base,{method:'POST',body}), detail:id=>apiRequest(path(id)), update:(id,body)=>apiRequest(path(id),{method:'PUT',body}), remove:id=>apiRequest(path(id),{method:'DELETE'}),
 members:id=>apiRequest(`${path(id)}/members`), changeMemberRole:(id,uid,role)=>apiRequest(`${path(id)}/members/${encodeURIComponent(uid)}`,{method:'PUT',body:{role}}), removeMember:(id,uid)=>apiRequest(`${path(id)}/members/${encodeURIComponent(uid)}`,{method:'DELETE'}),
 listInvites:id=>apiRequest(`${path(id)}/invites`), createInvite:(id,role,maxUses)=>apiRequest(`${path(id)}/invites`,{method:'POST',body:{role,maxUses}}), removeInvite:(id,inviteId)=>apiRequest(`${path(id)}/invites/${encodeURIComponent(inviteId)}`,{method:'DELETE'}), resolveInvite:link=>apiRequest(`${base}/invites/resolve`,{method:'POST',body:{link}}), join:link=>apiRequest(`${base}/invites/join`,{method:'POST',body:{link}}),
};
