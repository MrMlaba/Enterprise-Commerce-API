import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { SUPPORTED_CURRENCIES, type Currency } from '../types/api'

const STORAGE_KEY = 'ec_display_currency'

interface DisplayCurrencyContextValue {
  displayCurrency: Currency
  setDisplayCurrency: (currency: Currency) => void
}

const DisplayCurrencyContext = createContext<DisplayCurrencyContextValue | null>(null)

function readStoredCurrency(): Currency {
  const stored = localStorage.getItem(STORAGE_KEY)
  return stored && (SUPPORTED_CURRENCIES as readonly string[]).includes(stored) ? (stored as Currency) : 'USD'
}

// A per-viewer browsing preference, not account data — deliberately not synced to the backend, and
// unrelated to what currency a product is actually priced/transacted in (see lib/currency.ts).
export function DisplayCurrencyProvider({ children }: { children: ReactNode }) {
  const [displayCurrency, setDisplayCurrencyState] = useState<Currency>(readStoredCurrency)

  const setDisplayCurrency = useCallback((currency: Currency) => {
    localStorage.setItem(STORAGE_KEY, currency)
    setDisplayCurrencyState(currency)
  }, [])

  const value = useMemo(() => ({ displayCurrency, setDisplayCurrency }), [displayCurrency, setDisplayCurrency])

  return <DisplayCurrencyContext.Provider value={value}>{children}</DisplayCurrencyContext.Provider>
}

export function useDisplayCurrency(): DisplayCurrencyContextValue {
  const context = useContext(DisplayCurrencyContext)
  if (!context) throw new Error('useDisplayCurrency must be used within a DisplayCurrencyProvider')
  return context
}
