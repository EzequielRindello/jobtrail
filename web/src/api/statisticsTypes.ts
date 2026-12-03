import type { ApplicationStage } from './applicationTypes';

export interface WeekCount {
  weekStart: string;
  count: number;
}

export interface ResponseRateStats {
  appliedCount: number;
  respondedCount: number;
  percentage: number | null;
  // Average days from Applied to the first answer (interview, offer or rejection).
  averageDaysToFirstResponse: number | null;
}

export interface StageDuration {
  stage: ApplicationStage;
  averageDays: number | null;
}

// Counts by the stage each application is in now.
export interface SummaryStats {
  total: number;
  saved: number;
  // In Applied or Interview.
  active: number;
  rejected: number;
  // In Applied for two weeks or more without an answer.
  awaitingResponse: number;
}

// Of the applications that reached Applied, how many got further.
export interface FunnelStats {
  applied: number;
  responded: number;
  interview: number;
  offer: number;
}

export interface ResumeVersionStats {
  // Null when the applications had no resume version.
  version: string | null;
  applied: number;
  responded: number;
  percentage: number | null;
}

export interface StatisticsResponse {
  applicationsPerWeek: WeekCount[];
  responseRate: ResponseRateStats;
  averageDaysPerStage: StageDuration[];
  summary: SummaryStats;
  funnel: FunnelStats;
  resumeVersions: ResumeVersionStats[];
}
