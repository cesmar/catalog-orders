// Types that mirror the DTOs of the API (see the .http files in /http). Dates arrive as ISO strings.

export type Role = 'Admin' | 'Operador';

export interface SessionUser {
  userName: string;
  fullName: string;
  role: Role;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  user: SessionUser;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CategoryDto {
  id: number;
  name: string;
  isActive: boolean;
  activeProductCount: number;
}

export interface ProductListItemDto {
  id: number;
  name: string;
  price: number;
  stock: number;
  categoryId: number;
  categoryName: string;
  isActive: boolean;
}

export interface ProductDetailDto {
  id: number;
  name: string;
  description: string | null;
  price: number;
  stock: number;
  categoryId: number;
  categoryName: string;
  isActive: boolean;
  createdAt: string;
  createdBy: string;
  updatedAt: string | null;
  updatedBy: string | null;
}

/** 1 = Registrada, 2 = Anulada. */
export const OrderStatus = { Registered: 1, Cancelled: 2 } as const;
export type OrderStatus = (typeof OrderStatus)[keyof typeof OrderStatus];

export interface OrderListItemDto {
  id: number;
  orderDate: string;
  status: OrderStatus;
  statusName: string;
  total: number;
  itemCount: number;
  createdBy: string;
}

/** Line with the values stored when the order was registered, not the current ones of the product. */
export interface OrderLineDto {
  productId: number;
  productName: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

export interface OrderDetailDto {
  id: number;
  orderDate: string;
  status: OrderStatus;
  statusName: string;
  total: number;
  createdAt: string;
  createdBy: string;
  updatedAt: string | null;
  updatedBy: string | null;
  items: OrderLineDto[];
}

export interface ProductFilters {
  name?: string;
  categoryId?: number;
  isActive?: boolean;
  inStock?: boolean;
  page: number;
  pageSize: number;
}

/** Body to create or edit a product. */
export interface SaveProductRequest {
  name: string;
  description: string | null;
  price: number;
  stock: number;
  categoryId: number;
}

export interface OrderFilters {
  dateFrom?: string; // yyyy-MM-dd, Lima day
  dateTo?: string; // yyyy-MM-dd, Lima day
  status?: OrderStatus;
  page: number;
  pageSize: number;
}

export interface CreateOrderRequest {
  items: { productId: number; quantity: number }[];
}
