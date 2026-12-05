import type { TeaseAction } from './Base/TeaseAction';
import { TeaseActionType } from './Types/TeaseActionType';

export function describe(x: TeaseAction): string {
  switch (x.type) {
    case TeaseActionType.ShowImage:
      return x.imageUrl ?? x.id;
    case TeaseActionType.StopTimer:
      return `Stop timer ${x.timerId}`;
  }
  const exhaustive: never = x;
  return exhaustive;
}
