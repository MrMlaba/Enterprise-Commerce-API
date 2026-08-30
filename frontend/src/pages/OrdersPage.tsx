import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/api'
import type { OrderDto, PagedResult } from '../types/api'
import StatusBadge from '../components/StatusBadge'
import Pagination from '../components/Pagination'
import ErrorMessage from '../components/ErrorMessage'

function formatPrice(price: number) {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(price)
}

export default function OrdersPage() {
  const [page, setPage] = useState(1)

  const { data: orders, isLoading, error } = useQuery({
    queryKey: ['orders', page],
    queryFn: () => api.get<PagedResult<OrderDto>>(`/api/v1/orders?page=${page}&pageSize=10`),
  })

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="text-2xl font-semibold text-slate-900">Your orders</h1>

      {error && <ErrorMessage error={error} />}
      {isLoading && <p className="mt-4 text-sm text-slate-500">Loading…</p>}

      {orders && orders.items.length === 0 && (
        <p className="mt-4 text-sm text-slate-500">
          No orders yet —{' '}
          <Link to="/" className="font-medium text-slate-900 hover:underline">
            browse products
          </Link>{' '}
          to get started.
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
                <p className="text-xs text-slate-400">{new Date(order.createdAt).toLocaleString()} · {order.items.length} item(s)</p>
              </div>
              <div className="flex items-center gap-4">
                <span className="font-medium text-slate-900">{formatPrice(order.total)}</span>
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
