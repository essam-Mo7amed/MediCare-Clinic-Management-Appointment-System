import { useEffect, useRef, useState } from 'react';
import Chart from 'chart.js/auto';

function readThemePalette() {
  if (typeof window === 'undefined' || typeof getComputedStyle === 'undefined') {
    return { text: '#0b2a2c', muted: '#52706f', grid: 'rgba(11, 42, 44, 0.12)' };
  }
  const styles = getComputedStyle(document.documentElement);
  return {
    text: styles.getPropertyValue('--text-primary').trim() || '#0b2a2c',
    muted: styles.getPropertyValue('--text-muted').trim() || '#52706f',
    grid: styles.getPropertyValue('--border-subtle').trim() || 'rgba(11, 42, 44, 0.12)',
  };
}

export default function ChartCanvas({ type, data, options, label, height = 240 }) {
  const canvasRef = useRef(null);
  const [themeRevision, setThemeRevision] = useState(0);

  useEffect(() => {
    if (typeof MutationObserver === 'undefined') return undefined;
    const observer = new MutationObserver(() => setThemeRevision((r) => r + 1));
    observer.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ['data-bs-theme'],
    });
    return () => observer.disconnect();
  }, []);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return undefined;
    const palette = readThemePalette();
    const themedScales =
      type === 'doughnut' || type === 'pie'
        ? options?.scales
        : {
            x: {
              ...(options?.scales?.x || {}),
              ticks: { color: palette.muted, ...(options?.scales?.x?.ticks || {}) },
              grid: { color: palette.grid, ...(options?.scales?.x?.grid || {}) },
            },
            y: {
              ...(options?.scales?.y || {}),
              ticks: { color: palette.muted, ...(options?.scales?.y?.ticks || {}) },
              grid: { color: palette.grid, ...(options?.scales?.y?.grid || {}) },
            },
          };

    const instance = new Chart(canvas, {
      type,
      data,
      options: {
        responsive: true,
        maintainAspectRatio: false,
        ...options,
        plugins: {
          ...(options?.plugins || {}),
          legend: {
            ...(options?.plugins?.legend || {}),
            labels: {
              color: palette.text,
              ...(options?.plugins?.legend?.labels || {}),
            },
          },
        },
        ...(themedScales ? { scales: themedScales } : {}),
      },
    });
    return () => instance.destroy();
  }, [type, data, options, themeRevision]);

  return (
    <div style={{ position: 'relative', height: `${height}px`, width: '100%' }}>
      <canvas aria-label={label} ref={canvasRef} role="img" />
    </div>
  );
}
