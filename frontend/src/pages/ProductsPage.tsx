import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../lib/api'
import { useAuth } from '../lib/auth'
import type { CategoryDto, PagedResult, ProductDto } from '../types/api'
import StatusBadge from '../components/StatusBadge'
import Pagination from '../components/Pagination'
import ErrorMessage from '../components/ErrorMessage'

function formatPrice(price: number) {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(price)
}

export default function ProductsPage() {
  const { user, hasRole } = useAuth()
  const queryClient = useQueryClient()

  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const [category, setCategory] = useState('')
  const [addedProductId, setAddedProductId] = useState<string | null>(null)

  const { data: categories } = useQuery({
    queryKey: ['categories'],
    queryFn: () => api.get<CategoryDto[]>('/api/v1/categories'),
  })

  const params = new URLSearchParams({ page: String(page), pageSize: '12' })
  if (search) params.set('search', search)
  if (category) params.set('category', category)

  const {
    data: products,
    isLoading,
    error,
  } = useQuery({
    queryKey: ['products', page, search, category],
    queryFn: () => api.get<PagedResult<ProductDto>>(`/api/v1/products?${params.toString()}`),
  })

  const addToCart = useMutation({
    mutationFn: (productId: string) => api.post('/api/v1/cart/items', { productId, quantity: 1 }),
    onSuccess: (_, productId) => {
      queryClient.invalidateQueries({ queryKey: ['cart'] })
      setAddedProductId(productId)
      setTimeout(() => setAddedProductId(null), 1500)
    },
  })

  function handleSearchSubmit(event: FormEvent) {
    event.preventDefault()
    setPage(1)
    setSearch(searchInput)
  }

  return (
    <div>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Products</h1>
          <p className="mt-1 text-sm text-slate-500">Browse the catalog — search, filter, and (if signed in) add items to your cart.</p>
        </div>

        <div className="flex flex-wrap gap-2">
          <form onSubmit={handleSearchSubmit} className="flex gap-2">
            <input
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Search products…"
              className="rounded-md border border-slate-300 px-3 py-1.5 text-sm focus:border-slate-500 focus:outline-none"
            />
            <button type="submit" className="rounded-md border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-100">
              Search
            </button>
          </form>

          <select
            value={category}
            onChange={(e) => {
              setPage(1)
              setCategory(e.target.value)
            }}
            className="rounded-md border border-slate-300 px-3 py-1.5 text-sm focus:border-slate-500 focus:outline-none"
          >
            <option value="">All categories</option>
            {categories?.map((c) => (
              <option key={c.id} value={c.slug}>
                {c.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      <div className="mt-6">
        {error && <ErrorMessage error={error} />}
        {isLoading && <p className="text-sm text-slate-500">Loading…</p>}

        {products && products.items.length === 0 && (
          <div className="rounded-md border border-dashed border-slate-300 px-6 py-12 text-center text-sm text-slate-500">
            No products found.{' '}
            {hasRole('Manager', 'Admin') && (
              <>
                <Link to="/products/new" className="font-medium text-slate-900 hover:underline">
                  Create the first one
                </Link>
                .
              </>
            )}
          </div>
        )}

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {products?.items.map((product) => (
            <div key={product.id} className="flex flex-col rounded-lg border border-slate-200 bg-white p-4 shadow-sm">
              <div className="flex items-start justify-between gap-2">
                <h2 className="font-medium text-slate-900">{product.name}</h2>
                <StatusBadge status={product.status} />
              </div>
              <p className="mt-1 text-xs text-slate-400">{product.categoryName} · SKU {product.sku}</p>
              <p className="mt-2 flex-1 text-sm text-slate-600">{product.description}</p>
              <div className="mt-4 flex items-center justify-between">
                <span className="text-lg font-semibold text-slate-900">{formatPrice(product.price)}</span>
                <span className="text-xs text-slate-400">{product.totalStock} in stock</span>
              </div>

              {user && (
                <button
                  onClick={() => addToCart.mutate(product.id)}
                  disabled={addToCart.isPending || product.totalStock === 0}
                  className="mt-3 rounded-md bg-slate-900 px-3 py-2 text-sm font-medium text-white hover:bg-slate-800 disabled:opacity-50"
                >
                  {addedProductId === product.id ? 'Added ✓' : product.totalStock === 0 ? 'Out of stock' : 'Add to cart'}
                </button>
              )}
            </div>
          ))}
        </div>

        {addToCart.error && (
          <div className="mt-4">
            <ErrorMessage error={addToCart.error instanceof ApiError ? addToCart.error : null} />
          </div>
        )}

        {products && <Pagination page={products.page} totalPages={products.totalPages} onPageChange={setPage} />}
      </div>
    </div>
  )
}
