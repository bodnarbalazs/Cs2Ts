import type { TeaseAction } from './Base/TeaseAction';
import type { Operation } from './Operation';
import type { TimerAction } from './Timer/TimerAction';
import { TeaseActionType } from './Types/TeaseActionType';

export function describe(x: TeaseAction): string {
  switch (x.type) {
    case TeaseActionType.ShowImage:
      return x.imageUrl ?? x.id;
    case TeaseActionType.StartTimer:
      return `Start timer ${x.timerId} for ${x.milliseconds} ms`;
    case TeaseActionType.StopTimer:
      return `Stop timer ${x.timerId}`;
  }
  const exhaustive: never = x;
  return exhaustive;
}

export function remainingTime(x: TimerAction): number {
  if (x.type === TeaseActionType.StartTimer) {
    return x.milliseconds;
  }
  return 0;
}

export function operationCompleted(x: Operation): boolean {
  switch (x.type) {
    case 'completed':
      return true;
    case 'rejected':
      return false;
  }
  const exhaustive: never = x;
  return exhaustive;
}
