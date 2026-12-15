import { scoreboardApi } from '../api/scoreboardApi.js';
import { groupsService } from './groupsService.js';
import { normalizeScoreboard } from './scoreboardLogic.js';

export const scoreboardService = {
  async load(user, id) {
    const [group, raw] = await Promise.all([
      groupsService.detail(user, id),
      scoreboardApi.get(id),
    ]);
    return { group, board: normalizeScoreboard(raw) };
  },
};
