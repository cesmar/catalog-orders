import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  PagedResult,
  ProductDetailDto,
  ProductFilters,
  ProductListItemDto,
  SaveProductRequest,
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class ProductsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/products';

  list(filters: ProductFilters): Observable<PagedResult<ProductListItemDto>> {
    let params = new HttpParams().set('page', filters.page).set('pageSize', filters.pageSize);
    if (filters.name) {
      params = params.set('name', filters.name);
    }
    if (filters.categoryId !== undefined) {
      params = params.set('categoryId', filters.categoryId);
    }
    if (filters.isActive !== undefined) {
      params = params.set('isActive', filters.isActive);
    }
    if (filters.inStock !== undefined) {
      params = params.set('inStock', filters.inStock);
    }
    return this.http.get<PagedResult<ProductListItemDto>>(this.url, { params });
  }

  get(id: number): Observable<ProductDetailDto> {
    return this.http.get<ProductDetailDto>(`${this.url}/${id}`);
  }

  create(request: SaveProductRequest): Observable<ProductDetailDto> {
    return this.http.post<ProductDetailDto>(this.url, request);
  }

  update(id: number, request: SaveProductRequest): Observable<ProductDetailDto> {
    return this.http.put<ProductDetailDto>(`${this.url}/${id}`, request);
  }

  activate(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/activate`, null);
  }

  deactivate(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/deactivate`, null);
  }
}
