import { apiRequest } from './http.js';
const base = '/api/v1/auth';
export const authApi = {
  register: ({email,password}) => apiRequest(`${base}/register`, {method:'POST',body:{email,password}}),
  sendConfirmation: email => apiRequest(`${base}/register/confirmation`, {method:'POST',body:{email}}),
  verifyEmail: (email,password,code) => apiRequest(`${base}/register/confirmation-code`, {method:'POST',body:{email,password,code:Number(code)}}),
  login: (email,password) => apiRequest(`${base}/login`, {method:'POST',body:{email,password}}),
  logout: () => apiRequest(`${base}/logout`, {method:'POST'}),
  me: () => apiRequest(`${base}/me`),
  updateProfile: ({name,organization,status}) => apiRequest(`${base}/me`, {method:'PUT',body:{name,organization,status}}),
  testingAccounts: () => apiRequest(`${base}/me/testing-accounts`),
  linkTestingAccount: (platform,link) => apiRequest(`${base}/me/testing-accounts`, {method:'PUT',body:{platform,link}}),
  user: id => apiRequest(`/api/v1/users/${encodeURIComponent(id)}`),
};
