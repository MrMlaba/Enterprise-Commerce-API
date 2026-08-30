import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../lib/api'
import type { AddressRequest, CartDto, OrderDto } from '../types/api'
import ErrorMessage from '../components/ErrorMessage'
import Price from '../components/Price'

const EMPTY_ADDRESS: AddressRequest = { street: '', city: '', state: '', postalCode: '', country: '' }

export default function CartPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [showCheckout, setShowCheckout] = useState(false)
  const [address, setAddress] = useState<AddressRequest>(EMPTY_ADDRESS)
  // Generated once when checkout starts and reused across retries of the same attempt — demonstrates
  // the API's idempotency support (see backend README, Idempotency): a resubmit from a flaky network
  // returns the order already created for this key instead of creating a duplicate.
  const [idempotencyKey, setIdempotencyKey] = useState<string | null>(null)

  const { data: cart, isLoading } = useQuery({
    queryKey: ['cart'],
    queryFn: () => api.get<CartDto>('/api/v1/cart'),
  })

  const updateQuantity = useMutation({
    mutationFn: ({ productId, quantity }: { productId: string; quantity: number }) =>
      api.put(`/api/v1/cart/items/${productId}`, { quantity }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['cart'] }),
  })

  const removeItem = useMutation({
    mutationFn: (productId: string) => api.delete(`/api/v1/cart/items/${productId}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['cart'] }),
  })

  const placeOrder = useMutation({
    mutationFn: () => {
      const key = idempotencyKey ?? crypto.randomUUID()
      if (!idempotencyKey) setIdempotencyKey(key)
      return api.post<OrderDto>('/api/v1/orders', { shippingAddress: address }, { 'Idempotency-Key': key })
    },
    onSuccess: (order) => {
      queryClient.invalidateQueries({ queryKey: ['cart'] })
      queryClient.invalidateQueries({ queryKey: ['orders'] })
      navigate(`/orders/${order.id}`)
    },
  })

  function handleCheckoutSubmit(event: FormEvent) {
    event.preventDefault()
    placeOrder.mutate()
  }

  if (isLoading) return <p className="text-sm text-slate-500">Loading…</p>

  return (
    <div className="mx-auto max-w-2xl">
      <h1 className="text-2xl font-semibold text-slate-900">Your cart</h1>

      {!cart || cart.items.length === 0 ? (
        <p className="mt-4 text-sm text-slate-500">Your cart is empty.</p>
      ) : (
        <>
          <ul className="mt-6 divide-y divide-slate-200 rounded-md border border-slate-200 bg-white">
            {cart.items.map((item) => (
              <li key={item.productId} className="flex items-center justify-between gap-4 px-4 py-3">
                <div>
                  <p className="font-medium text-slate-900">{item.productName}</p>
                  <p className="text-xs text-slate-400">
                    SKU {item.sku} · <Price amount={item.unitPrice} currency={item.currency} /> each
                  </p>
                </div>
                <div className="flex items-center gap-3">
                  <input
                    type="number"
                    min={1}
                    max={1000}
                    value={item.quantity}
                    onChange={(e) => {
                      const quantity = Number(e.target.value)
                      if (quantity >= 1) updateQuantity.mutate({ productId: item.productId, quantity })
                    }}
                    className="w-16 rounded-md border border-slate-300 px-2 py-1 text-sm"
                  />
                  <span className="text-right text-sm font-medium text-slate-900">
                    <Price amount={item.lineTotal} currency={item.currency} />
                  </span>
                  <button
                    onClick={() => removeItem.mutate(item.productId)}
                    className="text-sm text-red-600 hover:underline"
                  >
                    Remove
                  </button>
                </div>
              </li>
            ))}
          </ul>

          <div className="mt-4 flex items-center justify-between border-t border-slate-200 pt-4">
            <span className="text-sm text-slate-500">{cart.totalItems} item(s)</span>
            <span className="text-lg font-semibold text-slate-900">
              Subtotal: <Price amount={cart.subtotal} currency={cart.items[0].currency} />
            </span>
          </div>

          {!showCheckout ? (
            <button
              onClick={() => setShowCheckout(true)}
              className="mt-4 w-full rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800"
            >
              Proceed to checkout
            </button>
          ) : (
            <form onSubmit={handleCheckoutSubmit} className="mt-6 space-y-3 rounded-md border border-slate-200 bg-white p-4">
              <h2 className="font-medium text-slate-900">Shipping address</h2>
              {placeOrder.error && <ErrorMessage error={placeOrder.error} />}

              <input
                required
                placeholder="Street"
                value={address.street}
                onChange={(e) => setAddress({ ...address, street: e.target.value })}
                className="w-full rounded-md border border-slate-300 px-3 py-2 text-sm"
              />
              <div className="grid grid-cols-2 gap-3">
                <input
                  required
                  placeholder="City"
                  value={address.city}
                  onChange={(e) => setAddress({ ...address, city: e.target.value })}
                  className="rounded-md border border-slate-300 px-3 py-2 text-sm"
                />
                <input
                  required
                  placeholder="State/Province"
                  value={address.state}
                  onChange={(e) => setAddress({ ...address, state: e.target.value })}
                  className="rounded-md border border-slate-300 px-3 py-2 text-sm"
                />
                <input
                  required
                  placeholder="Postal code"
                  value={address.postalCode}
                  onChange={(e) => setAddress({ ...address, postalCode: e.target.value })}
                  className="rounded-md border border-slate-300 px-3 py-2 text-sm"
                />
                <input
                  required
                  placeholder="Country"
                  value={address.country}
                  onChange={(e) => setAddress({ ...address, country: e.target.value })}
                  className="rounded-md border border-slate-300 px-3 py-2 text-sm"
                />
              </div>

              <button
                type="submit"
                disabled={placeOrder.isPending}
                className="w-full rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800 disabled:opacity-50"
              >
                {placeOrder.isPending ? 'Placing order…' : 'Place order'}
              </button>
            </form>
          )}
        </>
      )}
    </div>
  )
}
