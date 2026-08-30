import { Link, NavLink, Outlet } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../lib/auth'
import { useDisplayCurrency } from '../lib/displayCurrency'
import { api } from '../lib/api'
import { SUPPORTED_CURRENCIES, type CartDto, type Currency } from '../types/api'

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  `rounded-md px-3 py-2 text-sm font-medium transition-colors ${
    isActive ? 'bg-slate-900 text-white' : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900'
  }`

export default function Layout() {
  const { user, logout, hasRole } = useAuth()
  const { displayCurrency, setDisplayCurrency } = useDisplayCurrency()

  const { data: cart } = useQuery({
    queryKey: ['cart'],
    queryFn: () => api.get<CartDto>('/api/v1/cart'),
    enabled: !!user,
  })

  return (
    <div className="min-h-screen bg-slate-50">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-6xl items-center justify-between px-6 py-3">
          <Link to="/" className="text-lg font-semibold tracking-tight text-slate-900">
            Enterprise Commerce
          </Link>

          <nav className="flex items-center gap-1">
            <NavLink to="/" end className={navLinkClass}>
              Products
            </NavLink>
            {user && (
              <>
                <NavLink to="/cart" className={navLinkClass}>
                  Cart{cart && cart.totalItems > 0 ? ` (${cart.totalItems})` : ''}
                </NavLink>
                <NavLink to="/orders" className={navLinkClass}>
                  Orders
                </NavLink>
              </>
            )}
            {hasRole('Manager', 'Admin') && (
              <NavLink to="/products/new" className={navLinkClass}>
                + New Product
              </NavLink>
            )}
          </nav>

          <div className="flex items-center gap-3">
            <select
              value={displayCurrency}
              onChange={(e) => setDisplayCurrency(e.target.value as Currency)}
              title="Display currency — converts what's shown; you're still charged in each product's own currency."
              className="rounded-md border border-slate-300 px-2 py-1.5 text-sm focus:border-slate-500 focus:outline-none"
            >
              {SUPPORTED_CURRENCIES.map((currency) => (
                <option key={currency} value={currency}>
                  {currency}
                </option>
              ))}
            </select>

            {user ? (
              <>
                <span className="text-sm text-slate-500">
                  {user.email} <span className="text-slate-400">· {user.roles.join(', ')}</span>
                </span>
                <button
                  onClick={logout}
                  className="rounded-md border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-100"
                >
                  Log out
                </button>
              </>
            ) : (
              <>
                <Link to="/login" className="text-sm font-medium text-slate-700 hover:text-slate-900">
                  Log in
                </Link>
                <Link
                  to="/register"
                  className="rounded-md bg-slate-900 px-3 py-1.5 text-sm font-medium text-white hover:bg-slate-800"
                >
                  Sign up
                </Link>
              </>
            )}
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-6xl px-6 py-8">
        <Outlet />
      </main>
    </div>
  )
}
