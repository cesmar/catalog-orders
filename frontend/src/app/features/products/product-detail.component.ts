import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BehaviorSubject, EMPTY, catchError, combineLatest, filter, switchMap, tap } from 'rxjs';
import { ProductsApiService } from '../../core/api/products-api.service';
import { AuthService } from '../../core/auth/auth.service';
import { isContextError, problemMessage } from '../../core/http/problem-details';
import { ProductDetailDto } from '../../core/models/api.models';
import { confirm } from '../../shared/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { StatusChipComponent } from '../../shared/status-chip/status-chip.component';
import { ToastService } from '../../shared/toast.service';

/** Lima has no daylight saving time, so a fixed offset is enough (D25). */
const LIMA_OFFSET = '-0500';

@Component({
  selector: 'app-product-detail',
  imports: [
    CurrencyPipe,
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatProgressBarModule,
    EmptyStateComponent,
    StatusChipComponent,
  ],
  template: `
    <header class="page-header">
      <h1>Detalle del producto</h1>
      <a mat-button routerLink="/products">
        <mat-icon>arrow_back</mat-icon>
        Volver a productos
      </a>
    </header>

    @if (loading()) {
      <mat-progress-bar mode="indeterminate" aria-label="Cargando producto" />
    }

    @if (notFound()) {
      <app-empty-state icon="inventory_2" message="El producto no existe" />
    } @else if (product(); as product) {
      <mat-card>
        <mat-card-header>
          <mat-card-title>{{ product.name }}</mat-card-title>
          <mat-card-subtitle>
            <app-status-chip
              [label]="product.isActive ? 'Activo' : 'Inactivo'"
              [tone]="product.isActive ? 'success' : 'neutral'"
            />
          </mat-card-subtitle>
        </mat-card-header>

        <mat-card-content>
          <dl>
            <dt>Categoría</dt>
            <dd>{{ product.categoryName }}</dd>

            <dt>Descripción</dt>
            <dd>{{ product.description || 'Sin descripción' }}</dd>

            <dt>Precio</dt>
            <dd>{{ product.price | currency: 'PEN' }}</dd>

            <dt>Stock</dt>
            <dd>{{ product.stock }}</dd>

            <dt>Creado</dt>
            <dd>
              {{ product.createdAt | date: 'dd/MM/yyyy HH:mm' : limaOffset }} por
              {{ product.createdBy }}
            </dd>

            <dt>Última modificación</dt>
            <dd>
              @if (product.updatedAt) {
                {{ product.updatedAt | date: 'dd/MM/yyyy HH:mm' : limaOffset }} por
                {{ product.updatedBy }}
              } @else {
                Sin modificaciones
              }
            </dd>
          </dl>
        </mat-card-content>

        @if (isAdmin()) {
          <mat-card-actions>
            <a mat-button [routerLink]="['/products', product.id, 'edit']">
              <mat-icon>edit</mat-icon>
              Editar
            </a>
            <button mat-button type="button" (click)="toggle(product)">
              {{ product.isActive ? 'Desactivar' : 'Activar' }}
            </button>
          </mat-card-actions>
        }
      </mat-card>
    }
  `,
  styles: `
    mat-card {
      max-width: 720px;
    }
    dl {
      display: grid;
      grid-template-columns: max-content 1fr;
      gap: 12px 24px;
      margin: 16px 0 0;
    }
    dt {
      color: var(--mat-sys-on-surface-variant);
    }
    dd {
      margin: 0;
    }
  `,
})
export class ProductDetailComponent {
  private readonly api = inject(ProductsApiService);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);

  protected readonly isAdmin = inject(AuthService).isAdmin;
  protected readonly limaOffset = LIMA_OFFSET;

  protected readonly product = signal<ProductDetailDto | null>(null);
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
              this.product.set(null);
              this.notFound.set(isContextError(error));
              this.loading.set(false);
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((product) => {
        this.product.set(product);
        this.notFound.set(false);
        this.loading.set(false);
      });
  }

  protected toggle(product: ProductDetailDto): void {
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
          this.reload$.next();
        },
        error: (error: unknown) => {
          // For example a 409: the category of the product is inactive.
          if (isContextError(error)) {
            this.toast.error(problemMessage(error, 'No se pudo completar la acción.'));
            this.reload$.next();
          }
        },
      });
  }
}
