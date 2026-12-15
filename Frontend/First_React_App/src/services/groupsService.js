import {isTeacherAccount} from '../utils/profile.js';
import {groupsApi} from '../api/groupsApi.js';
import {validateGroup,validateInviteLimit} from './groupLogic.js';
export const isTeacher=isTeacherAccount;
export const roleLabel=role=>role==='manager'?'Manager':'Student';
const group=x=>({id:String(x.id),name:x.name,description:x.description,myRole:x.role,memberCount:x.userCount});
export const groupsService={
 async list(){return (await groupsApi.list()).map(group);},async detail(user,id){return group(await groupsApi.detail(id));},
 async create(user,values){await groupsApi.create(validateGroup(values));return null;},async update(user,id,values){await groupsApi.update(id,validateGroup(values));return this.detail(user,id);},remove:(user,id)=>groupsApi.remove(id),
 async members(user,id){return (await groupsApi.members(id)).map(x=>({...x,id:String(x.id)}));},changeMemberRole:(user,id,uid,role)=>groupsApi.changeMemberRole(id,uid,role),removeMember:(user,id,uid)=>groupsApi.removeMember(id,uid),
 // The API returns a complete invitation URL, not a token. Preserve it verbatim.
 async listInvites(user,id){return (await groupsApi.listInvites(id)).map(x=>({...x,id:String(x.id),link:x.link}));},createInvite:(user,id,role,limit)=>groupsApi.createInvite(id,role,validateInviteLimit(limit)),removeInvite:(user,id,inviteId)=>groupsApi.removeInvite(id,inviteId),
 async resolveInvite(user,input){const data=await groupsApi.resolveInvite(input);return {id:String(data.group.id),name:data.group.name,description:data.group.description,memberCount:data.group.userCount,role:data.role};},join:(user,input)=>groupsApi.join(input),
};
