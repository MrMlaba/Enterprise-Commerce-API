import type { Currency } from '../types/api'

// Static, illustrative rates (relative to USD) — NOT live market rates. A real implementation would
// pull these from a live FX API on a schedule; this is enough to demonstrate "browse in your own
// currency" without pretending to be a trading desk. See frontend README for why this stops at
// display-only conversion rather than letting a customer actually check out in a converted amount.
const RATES_TO_USD: Record<Currency, number> = {
  USD: 1,
  EUR: 0.92,
  GBP: 0.79,
  ZAR: 18.3,
  JPY: 149.5,
  AUD: 1.52,
  CAD: 1.36,
}

export function convertPrice(amount: number, from: Currency, to: Currency): number {
  if (from === to) return amount
  const amountInUsd = amount / RATES_TO_USD[from]
  return amountInUsd * RATES_TO_USD[to]
}
