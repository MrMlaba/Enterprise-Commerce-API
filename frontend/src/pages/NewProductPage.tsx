import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../lib/api'
import { SUPPORTED_CURRENCIES } from '../types/api'
import type {
  CategoryDto,
  CreateCategoryRequest,
  CreateProductRequest,
  CreateWarehouseRequest,
  Currency,
  InventoryItemDto,
  ProductDto,
  WarehouseDto,
} from '../types/api'
import ErrorMessage from '../components/ErrorMessage'

function slugify(name: string) {
  return name
    .trim()
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/(^-|-$)/g, '')
}

export default function NewProductPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const { data: categories } = useQuery({
    queryKey: ['categories'],
    queryFn: () => api.get<CategoryDto[]>('/api/v1/categories'),
  })

  const [form, setForm] = useState({ name: '', description: '', sku: '', price: '', currency: 'USD' as Currency, categoryId: '' })
  const [newCategoryName, setNewCategoryName] = useState('')
  const [createdProduct, setCreatedProduct] = useState<ProductDto | null>(null)

  function update<K extends keyof typeof form>(key: K, value: (typeof form)[K]) {
    setForm((prev) => ({ ...prev, [key]: value }))
  }

  const createCategory = useMutation({
    mutationFn: (request: CreateCategoryRequest) => api.post<CategoryDto>('/api/v1/categories', request),
    onSuccess: (category) => {
      queryClient.invalidateQueries({ queryKey: ['categories'] })
      update('categoryId', category.id)
      setNewCategoryName('')
    },
  })

  const createProduct = useMutation({
    mutationFn: (request: CreateProductRequest) => api.post<ProductDto>('/api/v1/products', request),
    onSuccess: (product) => {
      queryClient.invalidateQueries({ queryKey: ['products'] })
      setCreatedProduct(product)
    },
  })

  function handleCreateCategory(event: FormEvent) {
    event.preventDefault()
    if (!newCategoryName.trim()) return
    createCategory.mutate({ name: newCategoryName.trim(), slug: slugify(newCategoryName) })
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    createProduct.mutate({
      name: form.name,
      description: form.description,
      sku: form.sku,
      price: Number(form.price),
      currency: form.currency,
      categoryId: form.categoryId,
      status: 'Active',
      images: [],
    })
  }

  if (createdProduct) {
    return (
      <AddInitialStock
        product={createdProduct}
        onDone={() => navigate('/')}
        onCreateAnother={() => {
          setCreatedProduct(null)
          setForm({ name: '', description: '', sku: '', price: '', currency: form.currency, categoryId: form.categoryId })
        }}
      />
    )
  }

  return (
    <div className="mx-auto max-w-lg">
      <h1 className="text-2xl font-semibold text-slate-900">New product</h1>
      <p className="mt-1 text-sm text-slate-500">Manager/Admin only — demonstrates role-gated write access.</p>

      <div className="mt-6 rounded-md border border-slate-200 bg-white p-4">
        <p className="text-sm font-medium text-slate-700">Category</p>
        {categories && categories.length > 0 ? (
          <select
            value={form.categoryId}
            onChange={(e) => update('categoryId', e.target.value)}
            required
            className="mt-2 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
          >
            <option value="" disabled>
              Select a category…
            </option>
            {categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        ) : (
          <p className="mt-1 text-sm text-slate-500">No categories yet — create one below first.</p>
        )}

        <form onSubmit={handleCreateCategory} className="mt-3 flex gap-2">
          <input
            value={newCategoryName}
            onChange={(e) => setNewCategoryName(e.target.value)}
            placeholder="New category name"
            className="flex-1 rounded-md border border-slate-300 px-3 py-1.5 text-sm focus:border-slate-500 focus:outline-none"
          />
          <button
            type="submit"
            disabled={createCategory.isPending}
            className="rounded-md border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-100 disabled:opacity-50"
          >
            + Add
          </button>
        </form>
        {createCategory.error && (
          <div className="mt-2">
            <ErrorMessage error={createCategory.error} />
          </div>
        )}
      </div>

      <form onSubmit={handleSubmit} className="mt-6 space-y-4">
        {createProduct.error && <ErrorMessage error={createProduct.error} />}

        <div>
          <label className="block text-sm font-medium text-slate-700">Name</label>
          <input
            required
            value={form.name}
            onChange={(e) => update('name', e.target.value)}
            className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
          />
        </div>

        <div>
          <label className="block text-sm font-medium text-slate-700">Description</label>
          <textarea
            required
            value={form.description}
            onChange={(e) => update('description', e.target.value)}
            rows={3}
            className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
          />
        </div>

        <div>
          <label className="block text-sm font-medium text-slate-700">SKU</label>
          <input
            required
            value={form.sku}
            onChange={(e) => update('sku', e.target.value)}
            placeholder="letters, numbers, hyphens"
            className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
          />
        </div>

        <div className="grid grid-cols-2 gap-3">
          <div>
            <label className="block text-sm font-medium text-slate-700">Price</label>
            <input
              required
              type="number"
              min="0.01"
              step="0.01"
              value={form.price}
              onChange={(e) => update('price', e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700">Currency</label>
            <select
              value={form.currency}
              onChange={(e) => update('currency', e.target.value as Currency)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
            >
              {SUPPORTED_CURRENCIES.map((currency) => (
                <option key={currency} value={currency}>
                  {currency}
                </option>
              ))}
            </select>
          </div>
        </div>

        <button
          type="submit"
          disabled={createProduct.isPending || !form.categoryId}
          className="w-full rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800 disabled:opacity-50"
        >
          {createProduct.isPending ? 'Creating…' : 'Create product'}
        </button>
      </form>
    </div>
  )
}

// A freshly-created product has no stock anywhere (Product and InventoryItem are deliberately
// separate — see backend README) — without this step the demo would create products that can never
// actually be added to a cart, since every warehouse would show zero available.
interface AddInitialStockProps {
  product: ProductDto
  onDone: () => void
  onCreateAnother: () => void
}

function AddInitialStock({ product, onDone, onCreateAnother }: AddInitialStockProps) {
  const queryClient = useQueryClient()
  const { data: warehouses } = useQuery({
    queryKey: ['warehouses'],
    queryFn: () => api.get<WarehouseDto[]>('/api/v1/warehouses'),
  })

  const [warehouseId, setWarehouseId] = useState('')
  const [newWarehouseName, setNewWarehouseName] = useState('')
  const [quantity, setQuantity] = useState('50')
  const [adjusted, setAdjusted] = useState(false)

  const createWarehouse = useMutation({
    mutationFn: (request: CreateWarehouseRequest) => api.post<WarehouseDto>('/api/v1/warehouses', request),
    onSuccess: (warehouse) => {
      queryClient.invalidateQueries({ queryKey: ['warehouses'] })
      setWarehouseId(warehouse.id)
      setNewWarehouseName('')
    },
  })

  const adjustStock = useMutation({
    mutationFn: () =>
      api.post<InventoryItemDto>('/api/v1/inventory/adjust', {
        productId: product.id,
        warehouseId,
        quantityChange: Number(quantity),
        reason: 'Initial stock (added via demo frontend)',
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['products'] })
      setAdjusted(true)
    },
  })

  function handleCreateWarehouse(event: FormEvent) {
    event.preventDefault()
    if (!newWarehouseName.trim()) return
    createWarehouse.mutate({ name: newWarehouseName.trim(), code: slugify(newWarehouseName).slice(0, 32).toUpperCase() })
  }

  function handleAdjustSubmit(event: FormEvent) {
    event.preventDefault()
    adjustStock.mutate()
  }

  return (
    <div className="mx-auto max-w-lg">
      <h1 className="text-2xl font-semibold text-slate-900">“{product.name}” created</h1>
      <p className="mt-1 text-sm text-slate-500">Give it some stock so customers can actually order it.</p>

      <div className="mt-6 rounded-md border border-slate-200 bg-white p-4">
        <p className="text-sm font-medium text-slate-700">Warehouse</p>
        {warehouses && warehouses.length > 0 ? (
          <select
            value={warehouseId}
            onChange={(e) => setWarehouseId(e.target.value)}
            className="mt-2 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
          >
            <option value="" disabled>
              Select a warehouse…
            </option>
            {warehouses.map((w) => (
              <option key={w.id} value={w.id}>
                {w.name}
              </option>
            ))}
          </select>
        ) : (
          <p className="mt-1 text-sm text-slate-500">No warehouses yet — create one below first.</p>
        )}

        <form onSubmit={handleCreateWarehouse} className="mt-3 flex gap-2">
          <input
            value={newWarehouseName}
            onChange={(e) => setNewWarehouseName(e.target.value)}
            placeholder="New warehouse name"
            className="flex-1 rounded-md border border-slate-300 px-3 py-1.5 text-sm focus:border-slate-500 focus:outline-none"
          />
          <button
            type="submit"
            disabled={createWarehouse.isPending}
            className="rounded-md border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-100 disabled:opacity-50"
          >
            + Add
          </button>
        </form>
        {createWarehouse.error && (
          <div className="mt-2">
            <ErrorMessage error={createWarehouse.error} />
          </div>
        )}
      </div>

      {adjusted ? (
        <div className="mt-6 rounded-md border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">
          Stock added. {product.name} is ready to order.
        </div>
      ) : (
        <form onSubmit={handleAdjustSubmit} className="mt-6 flex items-end gap-3">
          {adjustStock.error && <ErrorMessage error={adjustStock.error} />}
          <div className="flex-1">
            <label className="block text-sm font-medium text-slate-700">Quantity on hand</label>
            <input
              type="number"
              min="1"
              value={quantity}
              onChange={(e) => setQuantity(e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
            />
          </div>
          <button
            type="submit"
            disabled={adjustStock.isPending || !warehouseId}
            className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800 disabled:opacity-50"
          >
            {adjustStock.isPending ? 'Adding…' : 'Add stock'}
          </button>
        </form>
      )}

      <div className="mt-6 flex justify-between text-sm">
        <button onClick={onCreateAnother} className="text-slate-500 hover:underline">
          Create another product
        </button>
        <button onClick={onDone} className="font-medium text-slate-900 hover:underline">
          {adjusted ? 'Done — back to products' : 'Skip for now'}
        </button>
      </div>
    </div>
  )
}
