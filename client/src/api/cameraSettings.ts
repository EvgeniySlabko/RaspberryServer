import { get, put } from './client';

export interface CameraSettingsDto {
  quality: number;
}

export function getCameraSettings(): Promise<CameraSettingsDto> {
  return get<CameraSettingsDto>('/camera/settings');
}

export function putCameraSettings(quality: number): Promise<CameraSettingsDto> {
  return put<CameraSettingsDto>('/camera/settings', { quality });
}
