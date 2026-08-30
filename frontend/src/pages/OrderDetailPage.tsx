import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../lib/api'
import { useAuth } from '../lib/auth'
import type { OrderDto, OrderStatus } from '../types/api'
import StatusBadge from '../components/StatusBadge'
import ErrorMessage from '../components/ErrorMessage'
import Price from '../components/Price'

const NEXT_LIFECYCLE_ACTION: Partial<Record<OrderStatus, { label: string; action: string }>> = {
  Pending: { label: 'Confirm order', action: 'confirm' },
  Confirmed: { label: 'Start processing', action: 'process' },
  Processing: { label: 'Mark shipped', action: 'ship' },
  Shipped: { label: 'Mark delivered', action: 'deliver' },
}

const CANCELLABLE_STATUSES: OrderStatus[] = ['Pending', 'Confirmed', 'Processing']

export default function OrderDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { hasRole } = useAuth()
  const queryClient = useQueryClient()
  const [cancelReason, setCancelReason] = useState('')

  const { data: order, isLoading, error } = useQuery({
    queryKey: ['orders', id],
    queryFn: () => api.get<OrderDto>(`/api/v1/orders/${id}`),
    enabled: !!id,
  })

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: ['orders', id] })
    queryClient.invalidateQueries({ queryKey: ['orders'] })
  }

  const transition = useMutation({
    mutationFn: (action: string) => api.post<OrderDto>(`/api/v1/orders/${id}/${action}`),
    onSuccess: invalidate,
  })

  const cancel = useMutation({
    mutationFn: () => api.post<OrderDto>(`/api/v1/orders/${id}/cancel`, { reason: cancelReason || undefined }),
    onSuccess: invalidate,
  })

  if (isLoading) return <p className="text-sm text-slate-500">Loading…</p>
  if (error) return <ErrorMessage error={error} />
  if (!order) return null

  const isManagerOrAdmin = hasRole('Manager', 'Admin')
  const nextAction = isManagerOrAdmin ? NEXT_LIFECYCLE_ACTION[order.status] : undefined
  const canCancel = CANCELLABLE_STATUSES.includes(order.status)

  return (
    <div className="mx-auto max-w-2xl">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">{order.orderNumber}</h1>
          <p className="text-sm text-slate-500">{new Date(order.createdAt).toLocaleString()}</p>
        </div>
        <StatusBadge status={order.status} />
      </div>

      {order.cancellationReason && (
        <p className="mt-3 rounded-md bg-red-50 px-4 py-2 text-sm text-red-800">
          Cancelled{order.cancelledAt ? ` on ${new Date(order.cancelledAt).toLocaleString()}` : ''}: {order.cancellationReason}
        </p>
      )}

      <div className="mt-6 rounded-md border border-slate-200 bg-white p-4">
        <h2 className="font-medium text-slate-900">Items</h2>
        <ul className="mt-2 divide-y divide-slate-100">
          {order.items.map((item) => (
            <li key={item.productId} className="flex items-center justify-between py-2 text-sm">
              <div>
                <p className="text-slate-900">{item.productName}</p>
                <p className="text-xs text-slate-400">
                  SKU {item.sku} · {item.quantity} × <Price amount={item.unitPrice} currency={order.currency} />
                </p>
              </div>
              <span className="font-medium text-slate-900">
                <Price amount={item.lineTotal} currency={order.currency} />
              </span>
            </li>
          ))}
        </ul>
        <div className="mt-3 flex justify-between border-t border-slate-200 pt-3 text-sm">
          <span className="text-slate-500">Subtotal</span>
          <span><Price amount={order.subtotal} currency={order.currency} /></span>
        </div>
        <div className="flex justify-between text-base font-semibold text-slate-900">
          <span>Total</span>
          <span><Price amount={order.total} currency={order.currency} /></span>
        </div>
      </div>

      <div className="mt-4 rounded-md border border-slate-200 bg-white p-4">
        <h2 className="font-medium text-slate-900">Shipping address</h2>
        <p className="mt-1 text-sm text-slate-600">
          {order.shippingAddress.street}
          <br />
          {order.shippingAddress.city}, {order.shippingAddress.state} {order.shippingAddress.postalCode}
          <br />
          {order.shippingAddress.country}
        </p>
      </div>

      {(nextAction || canCancel) && (
        <div className="mt-6 space-y-3">
          {(transition.error || cancel.error) && <ErrorMessage error={transition.error ?? cancel.error} />}

          <div className="flex flex-wrap gap-3">
            {nextAction && (
              <button
                onClick={() => transition.mutate(nextAction.action)}
                disabled={transition.isPending}
                className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800 disabled:opacity-50"
              >
                {nextAction.label}
              </button>
            )}
          </div>

          {canCancel && (
            <div className="flex flex-wrap items-center gap-2">
              <input
                value={cancelReason}
                onChange={(e) => setCancelReason(e.target.value)}
                placeholder="Cancellation reason (optional)"
                className="min-w-64 flex-1 rounded-md border border-slate-300 px-3 py-1.5 text-sm"
              />
              <button
                onClick={() => cancel.mutate()}
                disabled={cancel.isPending}
                className="rounded-md border border-red-300 px-4 py-1.5 text-sm font-medium text-red-700 hover:bg-red-50 disabled:opacity-50"
              >
                Cancel order
              </button>
            </div>
          )}
        </div>
      )}
    </div>
  )
}
