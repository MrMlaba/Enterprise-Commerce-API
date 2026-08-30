import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/api'
import { useAuth } from '../lib/auth'
import type { OrderDto, OrderStatus, PagedResult } from '../types/api'
import StatusBadge from '../components/StatusBadge'
import Pagination from '../components/Pagination'
import ErrorMessage from '../components/ErrorMessage'
import Price from '../components/Price'

const ALL_STATUSES: OrderStatus[] = ['Pending', 'Confirmed', 'Processing', 'Shipped', 'Delivered', 'Cancelled', 'Refunded']

export default function OrdersPage() {
  const { hasRole } = useAuth()
  const canSeeAllOrders = hasRole('Manager', 'Admin')

  const [scope, setScope] = useState<'mine' | 'all'>('mine')
  const [page, setPage] = useState(1)
  const [status, setStatus] = useState<OrderStatus | ''>('')

  const params = new URLSearchParams({ page: String(page), pageSize: '10' })
  if (scope === 'all' && status) params.set('status', status)

  const { data: orders, isLoading, error } = useQuery({
    queryKey: ['orders', scope, page, status],
    queryFn: () =>
      api.get<PagedResult<OrderDto>>(
        scope === 'mine' ? `/api/v1/orders?page=${page}&pageSize=10` : `/api/v1/orders/all?${params.toString()}`,
      ),
  })

  function changeScope(next: 'mine' | 'all') {
    setScope(next)
    setPage(1)
  }

  return (
    <div className="mx-auto max-w-3xl">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <h1 className="text-2xl font-semibold text-slate-900">{scope === 'mine' ? 'Your orders' : 'All orders'}</h1>

        {canSeeAllOrders && (
          <div className="flex items-center gap-2">
            <div className="flex rounded-md border border-slate-300 p-0.5 text-sm">
              <button
                onClick={() => changeScope('mine')}
                className={`rounded px-3 py-1 font-medium ${scope === 'mine' ? 'bg-slate-900 text-white' : 'text-slate-600 hover:bg-slate-100'}`}
              >
                My Orders
              </button>
              <button
                onClick={() => changeScope('all')}
                className={`rounded px-3 py-1 font-medium ${scope === 'all' ? 'bg-slate-900 text-white' : 'text-slate-600 hover:bg-slate-100'}`}
              >
                All Orders
              </button>
            </div>

            {scope === 'all' && (
              <select
                value={status}
                onChange={(e) => {
                  setPage(1)
                  setStatus(e.target.value as OrderStatus | '')
                }}
                className="rounded-md border border-slate-300 px-2 py-1.5 text-sm focus:border-slate-500 focus:outline-none"
              >
                <option value="">Any status</option>
                {ALL_STATUSES.map((s) => (
                  <option key={s} value={s}>
                    {s}
                  </option>
                ))}
              </select>
            )}
          </div>
        )}
      </div>

      {error && <ErrorMessage error={error} />}
      {isLoading && <p className="mt-4 text-sm text-slate-500">Loading…</p>}

      {orders && orders.items.length === 0 && (
        <p className="mt-4 text-sm text-slate-500">
          {scope === 'mine' ? (
            <>
              No orders yet —{' '}
              <Link to="/" className="font-medium text-slate-900 hover:underline">
                browse products
              </Link>{' '}
              to get started.
            </>
          ) : (
            'No orders match this filter.'
          )}
        </p>
      )}

      <ul className="mt-6 space-y-3">
        {orders?.items.map((order) => (
          <li key={order.id}>
            <Link
              to={`/orders/${order.id}`}
              className="flex items-center justify-between rounded-md border border-slate-200 bg-white px-4 py-3 hover:border-slate-300"
            >
              <div>
                <p className="font-medium text-slate-900">{order.orderNumber}</p>
                <p className="text-xs text-slate-400">
                  {new Date(order.createdAt).toLocaleString()} · {order.items.length} item(s)
                  {scope === 'all' && <> · Customer {order.userId.slice(0, 8)}</>}
                </p>
              </div>
              <div className="flex items-center gap-4">
                <span className="font-medium text-slate-900">
                  <Price amount={order.total} currency={order.currency} />
                </span>
                <StatusBadge status={order.status} />
              </div>
            </Link>
          </li>
        ))}
      </ul>

      {orders && <Pagination page={orders.page} totalPages={orders.totalPages} onPageChange={setPage} />}
    </div>
  )
}
