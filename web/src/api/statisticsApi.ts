import { apiRequest } from './client';
import { API_ENDPOINTS } from './constants';
import type { StatisticsResponse } from './statisticsTypes';

export async function getStatistics() {
  return apiRequest<StatisticsResponse>(API_ENDPOINTS.STATISTICS, undefined, 'GET');
}
