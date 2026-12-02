import type { ApplicationStage } from './applicationTypes';

export interface WeekCount {
  weekStart: string;
  count: number;
}

export interface ResponseRateStats {
  appliedCount: number;
  respondedCount: number;
  percentage: number | null;
}

export interface StageDuration {
  stage: ApplicationStage;
  averageDays: number | null;
}

export interface StatisticsResponse {
  applicationsPerWeek: WeekCount[];
  responseRate: ResponseRateStats;
  averageDaysPerStage: StageDuration[];
}
