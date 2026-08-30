// Mirrors the backend's DTOs field-for-field (camelCase on the wire, matching the API's default
// System.Text.Json settings) — see src/EnterpriseCommerce.Application/DTOs on the backend for the
// source of truth these are kept in sync with by hand.

export type Role = 'Admin' | 'Manager' | 'Customer'

export type ProductStatus = 'Draft' | 'Active' | 'Discontinued'
export type OrderStatus = 'Pending' | 'Confirmed' | 'Processing' | 'Shipped' | 'Delivered' | 'Cancelled' | 'Refunded'

// Mirrors the backend's Domain.Constants.Currencies allowlist — no conversion happens anywhere in
// this app (see the backend README, Design Decisions), so this is just what a product may be priced
// in, not a set of currencies the user can convert between.
export const SUPPORTED_CURRENCIES = ['USD', 'EUR', 'GBP', 'ZAR', 'JPY', 'AUD', 'CAD'] as const
export type Currency = (typeof SUPPORTED_CURRENCIES)[number]

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  email: string
  password: string
  firstName: string
  lastName: string
}

export interface UserDto {
  id: string
  email: string
  firstName: string
  lastName: string
  roles: Role[]
}

export interface AuthResponse {
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
  user: UserDto
}

export interface CategoryDto {
  id: string
  name: string
  slug: string
  description: string | null
  productCount: number
}

export interface ProductImageDto {
  id: string
  url: string
  altText: string | null
  displayOrder: number
  isPrimary: boolean
}

export interface ProductDto {
  id: string
  name: string
  description: string
  sku: string
  price: number
  currency: Currency
  status: ProductStatus
  categoryId: string
  categoryName: string
  totalStock: number
  images: ProductImageDto[]
  createdAt: string
  updatedAt: string | null
}

export interface CartItemDto {
  productId: string
  productName: string
  sku: string
  unitPrice: number
  currency: Currency
  quantity: number
  lineTotal: number
  imageUrl: string | null
}

export interface CartDto {
  id: string
  items: CartItemDto[]
  subtotal: number
  totalItems: number
  // Every item in a cart shares one currency (see the backend's CartService.AddItemAsync) — null
  // only when the cart is empty.
  currency: Currency | null
}

export interface AddressDto {
  street: string
  city: string
  state: string
  postalCode: string
  country: string
}

export interface OrderItemDto {
  productId: string
  productName: string
  sku: string
  unitPrice: number
  quantity: number
  lineTotal: number
}

export interface OrderDto {
  id: string
  // The customer who placed this order. Only meaningful in the Manager/Admin "All Orders" view —
  // a customer's own order list is already scoped to themselves. No email/name available here: the
  // backend deliberately never joins Domain/Application entities to Identity (see backend README).
  userId: string
  orderNumber: string
  status: OrderStatus
  subtotal: number
  total: number
  currency: Currency
  shippingAddress: AddressDto
  items: OrderItemDto[]
  cancelledAt: string | null
  cancellationReason: string | null
  createdAt: string
}

export interface WarehouseDto {
  id: string
  name: string
  code: string
  address: string | null
  isActive: boolean
}

export interface CreateWarehouseRequest {
  name: string
  code: string
  address?: string
}

export interface InventoryItemDto {
  id: string
  productId: string
  productName: string
  sku: string
  warehouseId: string
  warehouseName: string
  quantityOnHand: number
  quantityReserved: number
  quantityAvailable: number
}

export interface AdjustInventoryRequest {
  productId: string
  warehouseId: string
  quantityChange: number
  reason: string
}

export interface CreateCategoryRequest {
  name: string
  slug: string
  description?: string
}

export interface ProductImageRequest {
  url: string
  altText?: string
  displayOrder: number
  isPrimary: boolean
}

export interface CreateProductRequest {
  name: string
  description: string
  sku: string
  price: number
  currency: Currency
  categoryId: string
  status: ProductStatus
  images: ProductImageRequest[]
}

export interface AddCartItemRequest {
  productId: string
  quantity: number
}

export interface UpdateCartItemRequest {
  quantity: number
}

export interface AddressRequest {
  street: string
  city: string
  state: string
  postalCode: string
  country: string
}

export interface CreateOrderRequest {
  shippingAddress: AddressRequest
}

export interface CancelOrderRequest {
  reason?: string
}

export interface ProblemDetails {
  title?: string
  status?: number
  detail?: string
  traceId?: string
  errors?: Record<string, string[]>
}
