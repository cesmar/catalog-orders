import { CurrencyPipe } from '@angular/common';
import { Component, ElementRef, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  filter,
  map,
  of,
  switchMap,
  tap,
} from 'rxjs';
import { CategoriesApiService } from '../../core/api/categories-api.service';
import { ProductsApiService } from '../../core/api/products-api.service';
import { AuthService } from '../../core/auth/auth.service';
import { isContextError, problemMessage } from '../../core/http/problem-details';
import { ProductListItemDto } from '../../core/models/api.models';
import { confirm } from '../../shared/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { StatusChipComponent } from '../../shared/status-chip/status-chip.component';
import { ToastService } from '../../shared/toast.service';

type StatusFilter = 'all' | 'active' | 'inactive';

/** What the URL says: the filters of the last search plus the page. */
interface ListQuery {
  name: string;
  categoryId: number | null;
  status: StatusFilter;
  page: number; // 1-based, like the API
  pageSize: number;
}

const PAGE_SIZES = [10, 25, 50];
const DEFAULT_PAGE_SIZE = PAGE_SIZES[0];

function parseQuery(params: ParamMap): ListQuery {
  const number = (key: string) => Number.parseInt(params.get(key) ?? '', 10);
  const status = params.get('status');
  const pageSize = number('pageSize');
  const categoryId = number('categoryId');
  const page = number('page');

  return {
    name: params.get('name')?.trim() ?? '',
    categoryId: categoryId > 0 ? categoryId : null,
    status: status === 'active' || status === 'inactive' ? status : 'all',
    page: page > 0 ? page : 1,
    pageSize: PAGE_SIZES.includes(pageSize) ? pageSize : DEFAULT_PAGE_SIZE,
  };
}

/** Only what differs from the default goes in the URL, so it stays short. */
function toQueryParams(query: ListQuery) {
  return {
    name: query.name || null,
    categoryId: query.categoryId,
    status: query.status === 'all' ? null : query.status,
    page: query.page > 1 ? query.page : null,
    pageSize: query.pageSize !== DEFAULT_PAGE_SIZE ? query.pageSize : null,
  };
}

@Component({
  selector: 'app-product-list',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatSelectModule,
    MatTableModule,
    MatTooltipModule,
    EmptyStateComponent,
    StatusChipComponent,
  ],
  template: `
    <header class="page-header">
      <h1>Productos</h1>
    </header>

    <form class="filters" aria-label="Filtros" [formGroup]="filters" (ngSubmit)="search()">
      <mat-form-field appearance="outline">
        <mat-label>Nombre</mat-label>
        <input matInput #firstField formControlName="name" autocomplete="off" />
      </mat-form-field>

      <mat-form-field appearance="outline">
        <mat-label>Categoría</mat-label>
        <mat-select formControlName="categoryId">
          <mat-option [value]="null">Todas</mat-option>
          @for (category of categories(); track category.id) {
            <mat-option [value]="category.id">
              {{ category.name }}{{ category.isActive ? '' : ' (inactiva)' }}
            </mat-option>
          }
        </mat-select>
      </mat-form-field>

      <mat-form-field appearance="outline">
        <mat-label>Estado</mat-label>
        <mat-select formControlName="status">
          <mat-option value="all">Todos</mat-option>
          <mat-option value="active">Activos</mat-option>
          <mat-option value="inactive">Inactivos</mat-option>
        </mat-select>
      </mat-form-field>

      <button mat-flat-button type="submit" class="search-button">
        <mat-icon>search</mat-icon>
        Buscar
      </button>
      @if (isAdmin()) {
        <a mat-stroked-button class="new-button" routerLink="/products/new">
          <mat-icon>add</mat-icon>
          Nuevo producto
        </a>
      }
    </form>

    @if (loading()) {
      <mat-progress-bar mode="indeterminate" aria-label="Cargando productos" />
    }

    @if (!loading() && items().length === 0) {
      <app-empty-state message="No hay productos con esos filtros" />
    } @else {
      <div class="table-wrapper">
        <table mat-table [dataSource]="items()">
          <ng-container matColumnDef="name">
            <th mat-header-cell *matHeaderCellDef>Nombre</th>
            <td mat-cell *matCellDef="let product">{{ product.name }}</td>
          </ng-container>

          <ng-container matColumnDef="category">
            <th mat-header-cell *matHeaderCellDef>Categoría</th>
            <td mat-cell *matCellDef="let product">{{ product.categoryName }}</td>
          </ng-container>

          <ng-container matColumnDef="price">
            <th mat-header-cell *matHeaderCellDef class="number">Precio</th>
            <td mat-cell *matCellDef="let product" class="number">
              {{ product.price | currency: 'PEN' }}
            </td>
          </ng-container>

          <ng-container matColumnDef="stock">
            <th mat-header-cell *matHeaderCellDef class="number">Stock</th>
            <td mat-cell *matCellDef="let product" class="number">{{ product.stock }}</td>
          </ng-container>

          <ng-container matColumnDef="status">
            <th mat-header-cell *matHeaderCellDef>Estado</th>
            <td mat-cell *matCellDef="let product">
              <app-status-chip
                [label]="product.isActive ? 'Activo' : 'Inactivo'"
                [tone]="product.isActive ? 'success' : 'neutral'"
              />
            </td>
          </ng-container>

          <ng-container matColumnDef="actions">
            <th mat-header-cell *matHeaderCellDef>Acciones</th>
            <td mat-cell *matCellDef="let product">
              <a
                mat-icon-button
                class="action-view"
                matTooltip="Ver detalle"
                [attr.aria-label]="'Ver detalle de ' + product.name"
                [routerLink]="['/products', product.id]"
              >
                <mat-icon>visibility</mat-icon>
              </a>
              @if (isAdmin()) {
                <a
                  mat-icon-button
                  class="action-edit"
                  matTooltip="Editar"
                  [attr.aria-label]="'Editar ' + product.name"
                  [routerLink]="['/products', product.id, 'edit']"
                >
                  <mat-icon>edit</mat-icon>
                </a>
                <button
                  mat-icon-button
                  type="button"
                  [class.action-deactivate]="product.isActive"
                  [class.action-activate]="!product.isActive"
                  [matTooltip]="product.isActive ? 'Desactivar' : 'Activar'"
                  [attr.aria-label]="(product.isActive ? 'Desactivar ' : 'Activar ') + product.name"
                  (click)="toggle(product)"
                >
                  <mat-icon>{{ product.isActive ? 'block' : 'check_circle' }}</mat-icon>
                </button>
              }
            </td>
          </ng-container>

          <tr mat-header-row *matHeaderRowDef="columns"></tr>
          <tr mat-row *matRowDef="let row; columns: columns"></tr>
        </table>
      </div>
    }

    <mat-paginator
      [length]="total()"
      [pageIndex]="page() - 1"
      [pageSize]="pageSize()"
      [pageSizeOptions]="pageSizes"
      showFirstLastButtons
      (page)="onPage($event)"
    />
  `,
  styles: `
    .number {
      text-align: right;
    }
  `,
})
export class ProductListComponent {
  private readonly api = inject(ProductsApiService);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly isAdmin = inject(AuthService).isAdmin;
  protected readonly pageSizes = PAGE_SIZES;

  protected readonly filters = new FormGroup({
    name: new FormControl('', { nonNullable: true }),
    categoryId: new FormControl<number | null>(null),
    status: new FormControl<StatusFilter>('all', { nonNullable: true }),
  });

  // All categories, also the inactive ones: there are products in them.
  protected readonly categories = toSignal(
    inject(CategoriesApiService)
      .list({ page: 1, pageSize: 50 })
      .pipe(
        map((result) => result.items),
        catchError(() => of([])),
      ),
    { initialValue: [] },
  );

  protected readonly items = signal<ProductListItemDto[]>([]);
  protected readonly total = signal(0);
  protected readonly loading = signal(false);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(DEFAULT_PAGE_SIZE);

  // Everyone sees the actions column: "Ver detalle" is for all, the rest only for the Admin.
  protected readonly columns = ['name', 'category', 'price', 'stock', 'status', 'actions'];

  private readonly firstField = viewChild<ElementRef<HTMLInputElement>>('firstField');

  private readonly refresh$ = new BehaviorSubject<void>(undefined);
  private current: ListQuery = parseQuery(this.route.snapshot.queryParamMap);

  constructor() {
    afterNextRender(() => this.firstField()?.nativeElement.focus());
    // The URL is the source of truth: reload, back and forward all end up here.
    const query$ = this.route.queryParamMap.pipe(
      map(parseQuery),
      tap((query) => {
        this.current = query;
        this.filters.setValue({ name: query.name, categoryId: query.categoryId, status: query.status });
        this.page.set(query.page);
        this.pageSize.set(query.pageSize);
      }),
    );

    // Every change cancels the previous request, so an old answer never overwrites a newer one.
    combineLatest([query$, this.refresh$])
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap(([query]) =>
          this.api
            .list({
              name: query.name || undefined,
              categoryId: query.categoryId ?? undefined,
              isActive: query.status === 'all' ? undefined : query.status === 'active',
              page: query.page,
              pageSize: query.pageSize,
            })
            .pipe(catchError(() => of(null))),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (!result) {
          return;
        }
        // The last row of the last page was removed: go back one page.
        if (result.items.length === 0 && this.current.page > 1) {
          this.go({ ...this.current, page: this.current.page - 1 }, true);
          return;
        }
        this.items.set(result.items);
        this.total.set(result.totalCount);
      });
  }

  /** The filters apply only when the user presses "Buscar" (or Enter in the name field). */
  protected search(): void {
    const { name, categoryId, status } = this.filters.getRawValue();
    const next: ListQuery = { ...this.current, name: name.trim(), categoryId, status, page: 1 };

    const unchanged =
      next.name === this.current.name &&
      next.categoryId === this.current.categoryId &&
      next.status === this.current.status &&
      next.page === this.current.page;

    // Same filters: the URL does not change, so search again by hand.
    if (unchanged) {
      this.refresh$.next();
    } else {
      this.go(next);
    }
  }

  protected onPage(event: PageEvent): void {
    this.go({ ...this.current, page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  protected toggle(product: ProductListItemDto): void {
    const deactivate = product.isActive;

    confirm(this.dialog, {
      title: deactivate ? 'Desactivar producto' : 'Activar producto',
      message: `¿${deactivate ? 'Desactivar' : 'Activar'} el producto "${product.name}"?`,
    })
      .pipe(
        filter(Boolean),
        switchMap(() =>
          deactivate ? this.api.deactivate(product.id) : this.api.activate(product.id),
        ),
      )
      .subscribe({
        next: () => {
          this.toast.success(deactivate ? 'Producto desactivado.' : 'Producto activado.');
          this.refresh$.next();
        },
        error: (error: unknown) => {
          // For example a 409: the category of the product is inactive.
          if (isContextError(error)) {
            this.toast.error(problemMessage(error, 'No se pudo completar la acción.'));
            this.refresh$.next();
          }
        },
      });
  }

  private go(query: ListQuery, replaceUrl = false): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams(query),
      replaceUrl,
    });
  }
}
