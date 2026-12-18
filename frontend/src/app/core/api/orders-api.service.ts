import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CreateOrderRequest,
  OrderDetailDto,
  OrderFilters,
  OrderListItemDto,
  PagedResult,
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class OrdersApiService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/orders';

  list(filters: OrderFilters): Observable<PagedResult<OrderListItemDto>> {
    let params = new HttpParams().set('page', filters.page).set('pageSize', filters.pageSize);
    if (filters.dateFrom) {
      params = params.set('dateFrom', filters.dateFrom);
    }
    if (filters.dateTo) {
      params = params.set('dateTo', filters.dateTo);
    }
    if (filters.status !== undefined) {
      params = params.set('status', filters.status);
    }
    return this.http.get<PagedResult<OrderListItemDto>>(this.url, { params });
  }

  get(id: number): Observable<OrderDetailDto> {
    return this.http.get<OrderDetailDto>(`${this.url}/${id}`);
  }

  create(request: CreateOrderRequest): Observable<OrderDetailDto> {
    return this.http.post<OrderDetailDto>(this.url, request);
  }

  cancel(id: number): Observable<OrderDetailDto> {
    return this.http.post<OrderDetailDto>(`${this.url}/${id}/cancel`, null);
  }
}
