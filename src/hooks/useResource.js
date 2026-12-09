import { useEffect, useState } from 'react';
import { api } from '@/logic/api.js';

export function useResource(path, request = api, revision = 0) {
  const [result, setResult] = useState(null);
  useEffect(() => {
    if (!path) return;
    const controller = new AbortController();
    request(path, { signal: controller.signal })
      .then((data) => {
        if (!controller.signal.aborted) setResult({ path, revision, data });
      })
      .catch((error) => {
        if (!controller.signal.aborted) setResult({ path, revision, error: error.message });
      });
    return () => controller.abort();
  }, [path, request, revision]);
  return result?.path === path && result?.revision === revision
    ? result
    : { loading: Boolean(path) };
}
