import { convertPrice } from '../lib/currency'
import { useDisplayCurrency } from '../lib/displayCurrency'
import { formatPrice } from '../lib/format'
import type { Currency } from '../types/api'

interface PriceProps {
  amount: number
  currency: Currency
  className?: string
}

// Shows the amount converted into whatever the viewer picked in the nav — but always alongside the
// real, transacted currency when they differ, so nobody mistakes "displayed in ZAR" for "you'll be
// charged in ZAR." Checkout still happens in the product's actual currency; see lib/currency.ts.
export default function Price({ amount, currency, className }: PriceProps) {
  const { displayCurrency } = useDisplayCurrency()
  const converted = convertPrice(amount, currency, displayCurrency)

  return (
    <span className={className}>
      {formatPrice(converted, displayCurrency)}
      {displayCurrency !== currency && (
        <span className="ml-1 text-xs font-normal text-slate-400">
          (≈, priced in {currency})
        </span>
      )}
    </span>
  )
}
