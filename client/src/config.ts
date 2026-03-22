function getApiBase(): string {
  const useStatic = process.env.REACT_APP_USE_STATIC_API_URL === 'true';
  return useStatic ? 
    process.env.REACT_APP_API_URL as string : 
    window.location.origin;
}

export const config = {
  get apiUrl() {
    return getApiBase();
  },
  get streamUrl() {
    const base = getApiBase();
    return base ? `${base}/stream/video` : '/stream/video';
  },
  get wsUrl() {
    const base = getApiBase();
    return `${base.replace(/^http/, 'ws')}/ws`;
  },
  get videoWsUrl() {
    const base = getApiBase();
    return `${base.replace(/^http/, 'ws')}/stream/video/ws`;
  },
  get cameraSettingsUrl() {
    const base = getApiBase();
    return base ? `${base}/camera/settings` : '/camera/settings';
  },
};
