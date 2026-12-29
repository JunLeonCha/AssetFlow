import { useCallback, useEffect, useRef, useState } from 'react';

export type AsyncState<T> =
  { status: 'loading' } | { status: 'error'; error: unknown } | { status: 'ready'; data: T };

/**
 * Charge une ressource à chaque changement de `key` (typiquement les filtres sérialisés dans l'URL).
 * Les réponses périmées sont ignorées grâce à AbortController.
 */
export function useAsyncResource<T>(key: string, load: (signal: AbortSignal) => Promise<T>) {
  const [state, setState] = useState<AsyncState<T>>({ status: 'loading' });
  const [version, setVersion] = useState(0);
  const loaderRef = useRef(load);

  useEffect(() => {
    loaderRef.current = load;
  }, [load]);

  useEffect(() => {
    const controller = new AbortController();

    loaderRef.current(controller.signal).then(
      (data) => {
        if (!controller.signal.aborted) {
          setState({ status: 'ready', data });
        }
      },
      (error: unknown) => {
        if (!controller.signal.aborted) {
          setState({ status: 'error', error });
        }
      },
    );

    return () => controller.abort();
  }, [key, version]);

  const reload = useCallback(() => {
    setState({ status: 'loading' });
    setVersion((current) => current + 1);
  }, []);

  return { state, reload };
}
