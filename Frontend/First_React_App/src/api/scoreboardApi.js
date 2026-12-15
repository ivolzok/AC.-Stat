import { apiRequest } from './http.js';

// Общая таблица результатов для всех членов группы.
// Доступ к группе проверяется на сервере.
export const scoreboardApi = {
  get(groupId) {
    return apiRequest(`/api/v1/groups/${encodeURIComponent(groupId)}/results`);
  },
};
