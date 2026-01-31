function getApiBase(): string {
  const useStatic = process.env.REACT_APP_USE_STATIC_API_URL === 'true';
  return useStatic ? 
    process.env.REACT_APP_USE_STATIC_API_URL as string : 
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
    if (base) {
      const wsBase = base.replace(/^http/, 'ws');
      return `${wsBase}/ws`;
    }
    if (typeof window !== 'undefined') {
      return `ws//${window.location.host}/ws`;
    }
    return 'ws://localhost/ws';
  },
};
