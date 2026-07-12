import { useCallback, useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'

interface State<T> {
  data?: T
  loading: boolean
  error?: string
}

/**
 * Loads data and optionally polls on an interval.
 * immediate=false skips mount-time loading until the first manual refresh;
 * polling also waits for that first call.
 */
export function useApi<T>(fetcher: () => Promise<T>, pollMs?: number, immediate = true) {
  const { t } = useTranslation('common')
  const [state, setState] = useState<State<T>>({ loading: immediate })
  const fetcherRef = useRef(fetcher)
  fetcherRef.current = fetcher

  const refresh = useCallback(async (silent = false) => {
    if (!silent) setState((s) => ({ ...s, loading: true }))
    try {
      const data = await fetcherRef.current()
      setState({ data, loading: false })
    } catch (e) {
      const msg = (e as { message?: string })?.message ?? t('errors.generic')
      setState((s) => ({ ...s, loading: false, error: msg }))
    }
  }, [t])

  useEffect(() => {
    if (!immediate) return
    refresh()
    if (!pollMs) return
    const id = setInterval(() => refresh(true), pollMs)
    return () => clearInterval(id)
  }, [refresh, pollMs, immediate])

  return { ...state, refresh }
}
