import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, ElementRef, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerIntl, MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import { BehaviorSubject, catchError, combineLatest, map, of, switchMap, tap } from 'rxjs';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { OrderListItemDto, OrderStatus } from '../../core/models/api.models';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { SpanishDatepickerIntl } from '../../shared/spanish-datepicker-intl';
import { StatusChipComponent } from '../../shared/status-chip/status-chip.component';

/** Lima has no daylight saving time, so a fixed offset is enough (D25). */
const LIMA_OFFSET = '-0500';

type StatusFilter = 'all' | 'registered' | 'cancelled';

/** What the URL says: the filters of the last search plus the page. Dates are yyyy-MM-dd. */
interface ListQuery {
  dateFrom: string | null;
  dateTo: string | null;
  status: StatusFilter;
  page: number; // 1-based, like the API
  pageSize: number;
}

const PAGE_SIZES = [10, 25, 50];
const DEFAULT_PAGE_SIZE = PAGE_SIZES[0];

/** Builds the yyyy-MM-dd of the day the user picked, by hand: toISOString would shift it to UTC. */
function formatDay(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

/** Reads a yyyy-MM-dd as a local date, or null if it is not a real day. */
function parseDay(value: string | null): Date | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value ?? '');
  if (!match) {
    return null;
  }
  const [year, month, day] = [Number(match[1]), Number(match[2]), Number(match[3])];
  const date = new Date(year, month - 1, day);
  return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day
    ? date
    : null;
}

function parseQuery(params: ParamMap): ListQuery {
  const number = (key: string) => Number.parseInt(params.get(key) ?? '', 10);
  const status = params.get('status');
  const pageSize = number('pageSize');
  const page = number('page');
  const dateFrom = params.get('dateFrom');
  const dateTo = params.get('dateTo');

  return {
    dateFrom: parseDay(dateFrom) ? dateFrom : null,
    dateTo: parseDay(dateTo) ? dateTo : null,
    status: status === 'registered' || status === 'cancelled' ? status : 'all',
    page: page > 0 ? page : 1,
    pageSize: PAGE_SIZES.includes(pageSize) ? pageSize : DEFAULT_PAGE_SIZE,
  };
}

/** Only what differs from the default goes in the URL, so it stays short. */
function toQueryParams(query: ListQuery) {
  return {
    dateFrom: query.dateFrom,
    dateTo: query.dateTo,
    status: query.status === 'all' ? null : query.status,
    page: query.page > 1 ? query.page : null,
    pageSize: query.pageSize !== DEFAULT_PAGE_SIZE ? query.pageSize : null,
  };
}

function toStatus(filter: StatusFilter): OrderStatus | undefined {
  if (filter === 'registered') {
    return OrderStatus.Registered;
  }
  return filter === 'cancelled' ? OrderStatus.Cancelled : undefined;
}

@Component({
  selector: 'app-order-list',
  // Only this screen has a calendar, so its texts are provided here and stay out of the initial bundle.
  providers: [{ provide: MatDatepickerIntl, useClass: SpanishDatepickerIntl }],
  imports: [
    CurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatDatepickerModule,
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
      <h1>Historial de órdenes</h1>
    </header>

    <form class="filters" aria-label="Filtros" [formGroup]="filters" (ngSubmit)="search()">
      <mat-form-field appearance="outline">
        <mat-label>Rango de fechas</mat-label>
        <mat-date-range-input [rangePicker]="picker">
          <input matStartDate #firstField formControlName="dateFrom" placeholder="Desde" />
          <input matEndDate formControlName="dateTo" placeholder="Hasta" />
        </mat-date-range-input>
        <mat-datepicker-toggle matIconSuffix [for]="picker" />
        <mat-date-range-picker #picker />
        @if (filters.controls.dateFrom.hasError('matStartDateInvalid')) {
          <mat-error>La fecha inicial no es válida.</mat-error>
        } @else if (filters.controls.dateTo.hasError('matEndDateInvalid')) {
          <mat-error>La fecha final no es válida.</mat-error>
        }
      </mat-form-field>

      <mat-form-field appearance="outline">
        <mat-label>Estado</mat-label>
        <mat-select formControlName="status">
          <mat-option value="all">Todos</mat-option>
          <mat-option value="registered">Registradas</mat-option>
          <mat-option value="cancelled">Anuladas</mat-option>
        </mat-select>
      </mat-form-field>

      <button mat-flat-button type="submit" class="search-button">
        <mat-icon>search</mat-icon>
        Buscar
      </button>
      <a mat-stroked-button class="new-button" routerLink="/orders/new">
        <mat-icon>add_shopping_cart</mat-icon>
        Nueva orden
      </a>
    </form>

    @if (loading()) {
      <mat-progress-bar mode="indeterminate" aria-label="Cargando órdenes" />
    }

    @if (!loading() && items().length === 0) {
      <app-empty-state icon="receipt_long" message="No hay órdenes con esos filtros" />
    } @else {
      <div class="table-wrapper">
        <table mat-table [dataSource]="items()">
          <ng-container matColumnDef="id">
            <th mat-header-cell *matHeaderCellDef>N.º</th>
            <td mat-cell *matCellDef="let order">{{ order.id }}</td>
          </ng-container>

          <ng-container matColumnDef="date">
            <th mat-header-cell *matHeaderCellDef>Fecha</th>
            <td mat-cell *matCellDef="let order">
              {{ order.orderDate | date: 'dd/MM/yyyy HH:mm' : limaOffset }}
            </td>
          </ng-container>

          <ng-container matColumnDef="status">
            <th mat-header-cell *matHeaderCellDef>Estado</th>
            <td mat-cell *matCellDef="let order">
              <app-status-chip
                [label]="order.statusName"
                [tone]="order.status === cancelledStatus ? 'warn' : 'success'"
              />
            </td>
          </ng-container>

          <ng-container matColumnDef="total">
            <th mat-header-cell *matHeaderCellDef class="number">Total</th>
            <td mat-cell *matCellDef="let order" class="number">
              {{ order.total | currency: 'PEN' }}
            </td>
          </ng-container>

          <ng-container matColumnDef="itemCount">
            <th mat-header-cell *matHeaderCellDef class="number">Ítems</th>
            <td mat-cell *matCellDef="let order" class="number">{{ order.itemCount }}</td>
          </ng-container>

          <ng-container matColumnDef="createdBy">
            <th mat-header-cell *matHeaderCellDef>Usuario</th>
            <td mat-cell *matCellDef="let order">{{ order.createdBy }}</td>
          </ng-container>

          <ng-container matColumnDef="actions">
            <th mat-header-cell *matHeaderCellDef>Acciones</th>
            <td mat-cell *matCellDef="let order">
              <a
                mat-icon-button
                class="action-view"
                matTooltip="Ver detalle"
                [attr.aria-label]="'Ver detalle de la orden ' + order.id"
                [routerLink]="['/orders', order.id]"
              >
                <mat-icon>visibility</mat-icon>
              </a>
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
export class OrderListComponent {
  private readonly api = inject(OrdersApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly limaOffset = LIMA_OFFSET;
  protected readonly cancelledStatus = OrderStatus.Cancelled;
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly columns = ['id', 'date', 'status', 'total', 'itemCount', 'createdBy', 'actions'];

  protected readonly filters = new FormGroup({
    dateFrom: new FormControl<Date | null>(null),
    dateTo: new FormControl<Date | null>(null),
    status: new FormControl<StatusFilter>('all', { nonNullable: true }),
  });

  protected readonly items = signal<OrderListItemDto[]>([]);
  protected readonly total = signal(0);
  protected readonly loading = signal(false);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(DEFAULT_PAGE_SIZE);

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
        this.filters.setValue({
          dateFrom: parseDay(query.dateFrom),
          dateTo: parseDay(query.dateTo),
          status: query.status,
        });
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
              dateFrom: query.dateFrom ?? undefined,
              dateTo: query.dateTo ?? undefined,
              status: toStatus(query.status),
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
        // The page no longer exists: go back one page.
        if (result.items.length === 0 && this.current.page > 1) {
          this.go({ ...this.current, page: this.current.page - 1 }, true);
          return;
        }
        this.items.set(result.items);
        this.total.set(result.totalCount);
      });
  }

  /** The filters apply only when the user presses "Buscar". */
  protected search(): void {
    if (this.filters.invalid) {
      this.filters.markAllAsTouched();
      return;
    }

    const { dateFrom, dateTo, status } = this.filters.getRawValue();
    const next: ListQuery = {
      ...this.current,
      dateFrom: dateFrom ? formatDay(dateFrom) : null,
      dateTo: dateTo ? formatDay(dateTo) : null,
      status,
      page: 1,
    };

    const unchanged =
      next.dateFrom === this.current.dateFrom &&
      next.dateTo === this.current.dateTo &&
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

  private go(query: ListQuery, replaceUrl = false): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams(query),
      replaceUrl,
    });
  }
}
