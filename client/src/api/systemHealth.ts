import { get } from './client';

export interface SystemHealthDto {
  throttled: string;
  temperature: string;
  uptimeSeconds: number;
  undervoltageCount: number;
}

export function getSystemHealth(): Promise<SystemHealthDto> {
  return get<SystemHealthDto>('/system/health');
}

export function parseThrottled(hex: string): {
  undervoltageNow: boolean;
  cappedNow: boolean;
  throttledNow: boolean;
  undervoltageOccurred: boolean;
  cappedOccurred: boolean;
  throttledOccurred: boolean;
} {
  const match = hex.match(/0x([0-9a-fA-F]+)/);
  const val = match ? parseInt(match[1], 16) : 0;
  return {
    undervoltageNow: !!(val & 0x1),
    cappedNow: !!(val & 0x2),
    throttledNow: !!(val & 0x4),
    undervoltageOccurred: !!(val & 0x10000),
    cappedOccurred: !!(val & 0x20000),
    throttledOccurred: !!(val & 0x40000),
  };
}
