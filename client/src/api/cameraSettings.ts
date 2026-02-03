import { get, put } from './client';

export interface CameraSettingsDto {
  quality: number;
  fps: number;
}

export function getCameraSettings(): Promise<CameraSettingsDto> {
  return get<CameraSettingsDto>('/camera/settings');
}

export function putCameraSettings(quality: number, fps: number): Promise<CameraSettingsDto> {
  return put<CameraSettingsDto>('/camera/settings', { quality, fps });
}
