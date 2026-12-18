import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CategoryDto, PagedResult } from '../models/api.models';

export interface CategoryFilters {
  name?: string;
  isActive?: boolean;
  page: number;
  pageSize: number;
}

@Injectable({ providedIn: 'root' })
export class CategoriesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/categories';

  list(filters: CategoryFilters): Observable<PagedResult<CategoryDto>> {
    let params = new HttpParams().set('page', filters.page).set('pageSize', filters.pageSize);
    if (filters.name) {
      params = params.set('name', filters.name);
    }
    if (filters.isActive !== undefined) {
      params = params.set('isActive', filters.isActive);
    }
    return this.http.get<PagedResult<CategoryDto>>(this.url, { params });
  }

  create(name: string): Observable<CategoryDto> {
    return this.http.post<CategoryDto>(this.url, { name });
  }

  update(id: number, name: string): Observable<CategoryDto> {
    return this.http.put<CategoryDto>(`${this.url}/${id}`, { name });
  }

  activate(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/activate`, null);
  }

  deactivate(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/deactivate`, null);
  }
}
