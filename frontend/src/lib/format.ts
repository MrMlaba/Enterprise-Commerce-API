import type { Currency } from '../types/api'

// 'en-US' as the number-formatting locale (grouping/decimal separators) is independent of which
// currency is being formatted — Intl.NumberFormat gets the symbol, decimal places (JPY has none,
// most others have two), and placement right from the currency code itself.
export function formatPrice(amount: number, currency: Currency) {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency }).format(amount)
}
