import { useEffect, useRef, useState } from 'react';
import { Box, CircularProgress, Paper, Typography } from '@mui/material';
import { config } from './config';

const RETRY_DELAY_MS = 2000;
const RETRY_INTERVAL_MS = 5000;

export default function Camera() {
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(false);
  const canvasRef = useRef<HTMLCanvasElement>(null);

  useEffect(() => {
    let ws: WebSocket | null = null;
    let retryTimeout: ReturnType<typeof setTimeout> | null = null;
    let retryInterval: ReturnType<typeof setInterval> | null = null;
    let cancelled = false;

    const connect = () => {
      if (cancelled) return;

      ws = new WebSocket(config.videoWsUrl);
      ws.binaryType = 'blob';

      ws.onopen = () => {
        setLoading(false);
        setError(false);
        if (retryInterval) {
          clearInterval(retryInterval);
          retryInterval = null;
        }
      };

      ws.onmessage = (event: MessageEvent<Blob>) => {
        createImageBitmap(event.data).then((bitmap) => {
          const canvas = canvasRef.current;
          if (!canvas) return;
          const ctx = canvas.getContext('2d');
          if (!ctx) return;
          if (canvas.width !== bitmap.width) canvas.width = bitmap.width;
          if (canvas.height !== bitmap.height) canvas.height = bitmap.height;
          ctx.drawImage(bitmap, 0, 0);
          bitmap.close();
        });
      };

      ws.onerror = () => {
        setLoading(false);
        setError(true);
      };

      ws.onclose = () => {
        if (cancelled) return;
        setError(true);
        if (!retryInterval) {
          retryTimeout = setTimeout(() => {
            connect();
            retryInterval = setInterval(connect, RETRY_INTERVAL_MS);
          }, RETRY_DELAY_MS);
        }
      };
    };

    connect();

    return () => {
      cancelled = true;
      if (retryTimeout) clearTimeout(retryTimeout);
      if (retryInterval) clearInterval(retryInterval);
      ws?.close();
    };
  }, []);

  return (
    <Paper
      elevation={2}
      sx={{
        width: '100%',
        height: '100%',
        overflow: 'hidden',
        bgcolor: 'grey.900',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        position: 'relative',
        borderRadius: 2,
      }}
    >
      {error && (
        <Typography color="error" sx={{ position: 'absolute', p: 2, textAlign: 'center', zIndex: 1 }}>
          Video signal lost. Reconnecting automatically…
        </Typography>
      )}
      {loading && !error && (
        <CircularProgress sx={{ position: 'absolute', zIndex: 1 }} color="primary" />
      )}
      <Box
        component="canvas"
        ref={canvasRef}
        sx={{
          maxWidth: '100%',
          maxHeight: '100%',
          objectFit: 'contain',
          display: error ? 'none' : 'block',
        }}
      />
    </Paper>
  );
}
