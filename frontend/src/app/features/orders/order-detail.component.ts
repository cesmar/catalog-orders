import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BehaviorSubject, EMPTY, catchError, combineLatest, filter, switchMap, tap } from 'rxjs';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { AuthService } from '../../core/auth/auth.service';
import { isContextError, problemMessage } from '../../core/http/problem-details';
import { OrderDetailDto, OrderStatus } from '../../core/models/api.models';
import { confirm } from '../../shared/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { StatusChipComponent } from '../../shared/status-chip/status-chip.component';
import { ToastService } from '../../shared/toast.service';

/** Lima has no daylight saving time, so a fixed offset is enough (D25). */
const LIMA_OFFSET = '-0500';

@Component({
  selector: 'app-order-detail',
  imports: [
    CurrencyPipe,
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatProgressBarModule,
    MatTableModule,
    EmptyStateComponent,
    StatusChipComponent,
  ],
  template: `
    <header class="page-header">
      <h1>Detalle de la orden</h1>
      <a mat-button routerLink="/orders">
        <mat-icon>arrow_back</mat-icon>
        Volver al historial
      </a>
    </header>

    @if (loading()) {
      <mat-progress-bar mode="indeterminate" aria-label="Cargando orden" />
    }

    @if (notFound()) {
      <app-empty-state icon="receipt_long" message="La orden no existe" />
    } @else if (order(); as order) {
      <mat-card>
        <mat-card-header>
          <mat-card-title>Orden N.º {{ order.id }}</mat-card-title>
          <mat-card-subtitle>
            <app-status-chip
              [label]="order.statusName"
              [tone]="order.status === cancelledStatus ? 'warn' : 'success'"
            />
          </mat-card-subtitle>
        </mat-card-header>

        <mat-card-content>
          <dl>
            <dt>Fecha</dt>
            <dd>{{ order.orderDate | date: 'dd/MM/yyyy HH:mm' : limaOffset }}</dd>

            <dt>Total</dt>
            <dd>{{ order.total | currency: 'PEN' }}</dd>

            <dt>Registrada</dt>
            <dd>
              {{ order.createdAt | date: 'dd/MM/yyyy HH:mm' : limaOffset }} por
              {{ order.createdBy }}
            </dd>

            <dt>Última modificación</dt>
            <dd>
              @if (order.updatedAt) {
                {{ order.updatedAt | date: 'dd/MM/yyyy HH:mm' : limaOffset }} por
                {{ order.updatedBy }}
              } @else {
                Sin modificaciones
              }
            </dd>
          </dl>

          <div class="table-wrapper">
            <table mat-table [dataSource]="order.items">
              <ng-container matColumnDef="product">
                <th mat-header-cell *matHeaderCellDef>Producto</th>
                <td mat-cell *matCellDef="let line">{{ line.productName }}</td>
                <td mat-footer-cell *matFooterCellDef>Total</td>
              </ng-container>

              <ng-container matColumnDef="quantity">
                <th mat-header-cell *matHeaderCellDef class="number">Cantidad</th>
                <td mat-cell *matCellDef="let line" class="number">{{ line.quantity }}</td>
                <td mat-footer-cell *matFooterCellDef></td>
              </ng-container>

              <ng-container matColumnDef="unitPrice">
                <th mat-header-cell *matHeaderCellDef class="number">Precio unitario</th>
                <td mat-cell *matCellDef="let line" class="number">
                  {{ line.unitPrice | currency: 'PEN' }}
                </td>
                <td mat-footer-cell *matFooterCellDef></td>
              </ng-container>

              <ng-container matColumnDef="subtotal">
                <th mat-header-cell *matHeaderCellDef class="number">Subtotal</th>
                <td mat-cell *matCellDef="let line" class="number">
                  {{ line.subtotal | currency: 'PEN' }}
                </td>
                <td mat-footer-cell *matFooterCellDef class="number">
                  {{ order.total | currency: 'PEN' }}
                </td>
              </ng-container>

              <tr mat-header-row *matHeaderRowDef="columns"></tr>
              <tr mat-row *matRowDef="let row; columns: columns"></tr>
              <tr mat-footer-row *matFooterRowDef="columns"></tr>
            </table>
          </div>
        </mat-card-content>

        @if (isAdmin() && order.status === registeredStatus) {
          <mat-card-actions>
            <button mat-button type="button" (click)="cancel(order)">
              <mat-icon>block</mat-icon>
              Anular
            </button>
          </mat-card-actions>
        }
      </mat-card>
    }
  `,
  styles: `
    mat-card {
      max-width: 860px;
    }
    dl {
      display: grid;
      grid-template-columns: max-content 1fr;
      gap: 12px 24px;
      margin: 16px 0 24px;
    }
    dt {
      color: var(--mat-sys-on-surface-variant);
    }
    dd {
      margin: 0;
    }
    .number {
      text-align: right;
    }
  `,
})
export class OrderDetailComponent {
  private readonly api = inject(OrdersApiService);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);

  protected readonly isAdmin = inject(AuthService).isAdmin;
  protected readonly limaOffset = LIMA_OFFSET;
  protected readonly registeredStatus = OrderStatus.Registered;
  protected readonly cancelledStatus = OrderStatus.Cancelled;
  protected readonly columns = ['product', 'quantity', 'unitPrice', 'subtotal'];

  protected readonly order = signal<OrderDetailDto | null>(null);
  protected readonly loading = signal(true);
  protected readonly notFound = signal(false);

  private readonly reload$ = new BehaviorSubject<void>(undefined);

  constructor() {
    combineLatest([inject(ActivatedRoute).paramMap, this.reload$])
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap(([params]) =>
          this.api.get(Number(params.get('id'))).pipe(
            catchError((error: unknown) => {
              this.order.set(null);
              this.notFound.set(isContextError(error));
              this.loading.set(false);
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((order) => {
        this.order.set(order);
        this.notFound.set(false);
        this.loading.set(false);
      });
  }

  protected cancel(order: OrderDetailDto): void {
    confirm(this.dialog, {
      title: 'Anular orden',
      message: `¿Anular la orden N.º ${order.id}? El stock de sus productos se devolverá.`,
    })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.cancel(order.id)),
      )
      .subscribe({
        next: (cancelled) => {
          this.toast.success('Orden anulada.');
          this.order.set(cancelled);
        },
        error: (error: unknown) => {
          // For example a 409: the order was already cancelled.
          if (isContextError(error)) {
            this.toast.error(problemMessage(error, 'No se pudo anular la orden.'));
            this.reload$.next();
          }
        },
      });
  }
}
