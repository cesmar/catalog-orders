import { HttpErrorResponse } from '@angular/common/http';
import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, ElementRef, afterNextRender, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatAutocompleteModule, MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router } from '@angular/router';
import {
  catchError,
  debounceTime,
  distinctUntilChanged,
  filter,
  map,
  of,
  switchMap,
} from 'rxjs';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { ProductsApiService } from '../../core/api/products-api.service';
import { isContextError, toProblem } from '../../core/http/problem-details';
import { ProductListItemDto } from '../../core/models/api.models';
import { confirm } from '../../shared/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { ToastService } from '../../shared/toast.service';

const SEARCH_DEBOUNCE_MS = 300;
const MIN_SEARCH_LENGTH = 3;
const MAX_OPTIONS = 10;
const HIGHLIGHT_MS = 1500;

/** One line of the order. `stock` is what the user saw when searching, not a live value. */
interface OrderLine {
  productId: number;
  name: string;
  price: number;
  stock: number;
  quantity: FormControl<number | null>;
}

function wholeNumber(control: AbstractControl<number | null>): ValidationErrors | null {
  const value = control.value;
  return value === null || Number.isInteger(value) ? null : { integer: true };
}

/** The 409 of an order uses keys like `items[productId=5]`. Returns the product id, or null. */
function productIdOf(key: string): number | null {
  const match = /productId=(\d+)/.exec(key);
  return match ? Number(match[1]) : null;
}

@Component({
  selector: 'app-order-form',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    MatAutocompleteModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    EmptyStateComponent,
  ],
  template: `
    <header class="page-header">
      <h1>Nueva orden</h1>
    </header>

    <mat-card>
      <mat-card-content>
        <mat-form-field appearance="outline" class="search">
          <mat-label>Buscar producto</mat-label>
          <input
            matInput
            #firstField
            [formControl]="search"
            [matAutocomplete]="auto"
            autocomplete="off"
            placeholder="Nombre del producto"
          />
          <mat-icon matSuffix>search</mat-icon>
          <mat-hint>Escribe al menos {{ minSearchLength }} letras. Solo productos activos con stock.</mat-hint>
        </mat-form-field>
        <mat-autocomplete
          #auto="matAutocomplete"
          [displayWith]="clearText"
          (optionSelected)="add($event)"
        >
          @for (product of options(); track product.id) {
            <mat-option [value]="product">
              {{ product.name }} · {{ product.price | currency: 'PEN' }} · stock
              {{ product.stock }}
            </mat-option>
          }
          @if (noResults()) {
            <mat-option disabled>No se encontraron productos con stock</mat-option>
          }
        </mat-autocomplete>

        @if (conflict()) {
          <p class="notice" role="alert">
            <mat-icon>info</mat-icon>
            Algunos productos cambiaron mientras armabas la orden. Corrige las cantidades o vuelve
            a buscar el producto para ver su stock actual.
          </p>
        }

        @if (lines().length === 0) {
          <app-empty-state icon="add_shopping_cart" message="Busca y agrega productos a la orden" />
        } @else {
          <div class="table-wrapper">
            <table class="lines">
              <thead>
                <tr>
                  <th>Producto</th>
                  <th class="number">Precio</th>
                  <th class="number">Stock</th>
                  <th class="quantity">Cantidad</th>
                  <th class="number">Subtotal</th>
                  <th><span class="visually-hidden">Quitar</span></th>
                </tr>
              </thead>
              <tbody>
                @for (line of lines(); track line.productId) {
                  <tr [class.highlight]="highlighted() === line.productId">
                    <td>{{ line.name }}</td>
                    <td class="number">{{ line.price | currency: 'PEN' }}</td>
                    <td class="number">{{ line.stock }}</td>
                    <td class="quantity">
                      <mat-form-field appearance="outline" subscriptSizing="dynamic">
                        <input
                          matInput
                          type="number"
                          step="1"
                          min="1"
                          [max]="line.stock"
                          [formControl]="line.quantity"
                          [attr.data-line]="line.productId"
                          [attr.aria-label]="'Cantidad de ' + line.name"
                        />
                        @if (line.quantity.hasError('required')) {
                          <mat-error>Indica la cantidad.</mat-error>
                        } @else if (line.quantity.hasError('integer')) {
                          <mat-error>Debe ser un número entero.</mat-error>
                        } @else if (line.quantity.hasError('min')) {
                          <mat-error>Mínimo 1.</mat-error>
                        } @else if (line.quantity.hasError('max')) {
                          <mat-error>Máximo {{ line.stock }}.</mat-error>
                        }
                      </mat-form-field>
                    </td>
                    <td class="number">{{ subtotal(line) | currency: 'PEN' }}</td>
                    <td>
                      <button
                        mat-icon-button
                        type="button"
                        [attr.aria-label]="'Quitar ' + line.name"
                        (click)="remove(line)"
                      >
                        <mat-icon>delete</mat-icon>
                      </button>
                    </td>
                  </tr>
                  @for (message of lineErrors()[line.productId]; track message) {
                    <tr class="error-row">
                      <td colspan="6" role="alert">{{ message }}</td>
                    </tr>
                  }
                }
              </tbody>
            </table>
          </div>
        }

        <div class="summary">
          <p class="total">Total: {{ total() | currency: 'PEN' }}</p>
          <p class="hint">Total referencial; el importe final lo calcula el sistema.</p>
        </div>
      </mat-card-content>

      <mat-card-actions align="end">
        <button
          mat-flat-button
          type="button"
          [disabled]="lines().length === 0 || saving()"
          (click)="register()"
        >
          @if (saving()) {
            <mat-spinner diameter="20" />
          } @else {
            Registrar
          }
        </button>
      </mat-card-actions>
    </mat-card>
  `,
  styles: `
    mat-card {
      max-width: 960px;
    }
    .search {
      width: 100%;
      margin: 16px 0 24px;
    }
    .notice {
      display: flex;
      align-items: center;
      gap: 8px;
      margin: 0 0 16px;
      padding: 12px 16px;
      border-radius: 8px;
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
    }
    .table-wrapper {
      overflow-x: auto;
    }
    .lines {
      width: 100%;
      border-collapse: collapse;
    }
    .lines th,
    .lines td {
      padding: 8px 12px;
      text-align: left;
      border-bottom: 1px solid var(--mat-sys-outline-variant);
    }
    .lines th {
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-label-large);
    }
    .lines .number {
      text-align: right;
    }
    .lines .quantity {
      width: 140px;
    }
    .lines .quantity mat-form-field {
      width: 120px;
    }
    .highlight td {
      background: var(--mat-sys-secondary-container);
    }
    .lines .error-row td {
      color: var(--mat-sys-error);
      padding-top: 0;
      font: var(--mat-sys-body-small);
    }
    .summary {
      margin-top: 16px;
      text-align: right;
    }
    .summary p {
      margin: 0;
    }
    .total {
      font: var(--mat-sys-title-large);
    }
    .hint {
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-small);
    }
    .visually-hidden {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip: rect(0 0 0 0);
    }
  `,
})
export class OrderFormComponent {
  private readonly ordersApi = inject(OrdersApiService);
  private readonly productsApi = inject(ProductsApiService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly search = new FormControl<string | ProductListItemDto>('', { nonNullable: true });

  /** What the user typed (trimmed). Choosing an option sets an object, which counts as no text. */
  protected readonly term = toSignal(
    this.search.valueChanges.pipe(
      map((value) => (typeof value === 'string' ? value.trim() : '')),
    ),
    { initialValue: '' },
  );
  /** The options stay empty under MIN_SEARCH_LENGTH letters, so the panel has nothing to show. */
  protected readonly canSearch = computed(() => this.term().length >= MIN_SEARCH_LENGTH);
  protected readonly minSearchLength = MIN_SEARCH_LENGTH;

  /** Active products with stock that match the text. Each new text cancels the previous search. */
  private readonly results = toSignal(
    this.search.valueChanges.pipe(
      filter((value): value is string => typeof value === 'string'),
      map((value) => value.trim()),
      debounceTime(SEARCH_DEBOUNCE_MS),
      distinctUntilChanged(),
      switchMap((term) =>
        term.length < MIN_SEARCH_LENGTH
          ? of({ term, items: [] as ProductListItemDto[] })
          : this.productsApi
              .list({ name: term, isActive: true, inStock: true, page: 1, pageSize: MAX_OPTIONS })
              .pipe(
                map((result) => ({ term, items: result.items })),
                catchError(() => of({ term, items: [] as ProductListItemDto[] })),
              ),
      ),
    ),
    { initialValue: { term: '', items: [] as ProductListItemDto[] } },
  );
  protected readonly options = computed(() => (this.canSearch() ? this.results().items : []));
  /** True only when the search of the current text already answered with nothing. */
  protected readonly noResults = computed(
    () => this.canSearch() && this.results().term === this.term() && this.results().items.length === 0,
  );

  protected readonly lines = signal<OrderLine[]>([]);
  protected readonly saving = signal(false);
  protected readonly highlighted = signal<number | null>(null);
  /** Errors of the server per product id. */
  protected readonly lineErrors = signal<Record<number, string[]>>({});
  /** True after a 409: the stock or the state of some product changed. */
  protected readonly conflict = signal(false);

  /** Bumped when any quantity changes, so the totals are recalculated. */
  private readonly quantityChanges = signal(0);
  protected readonly total = computed(() => {
    this.quantityChanges();
    return this.round(this.lines().reduce((sum, line) => sum + this.subtotal(line), 0));
  });

  private readonly firstField = viewChild<ElementRef<HTMLInputElement>>('firstField');

  private highlightTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    afterNextRender(() => this.firstField()?.nativeElement.focus());
    this.destroyRef.onDestroy(() => clearTimeout(this.highlightTimer));
  }

  /** The search box is cleared after choosing a product, so the option shows no text. */
  protected clearText(): string {
    return '';
  }

  protected subtotal(line: OrderLine): number {
    this.quantityChanges();
    const quantity = line.quantity.value;
    return quantity !== null && quantity > 0 ? this.round(line.price * quantity) : 0;
  }

  protected add(event: MatAutocompleteSelectedEvent): void {
    const product = event.option.value as ProductListItemDto;
    this.search.setValue('');

    const existing = this.lines().find((line) => line.productId === product.id);
    if (existing) {
      this.refreshLine(existing, product);
      this.focusLine(product.id);
      return;
    }

    const quantity = new FormControl<number | null>(1, [
      Validators.required,
      Validators.min(1),
      Validators.max(product.stock),
      wholeNumber,
    ]);
    quantity.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.quantityChanges.update((n) => n + 1);
      this.clearLineError(product.id);
    });

    this.lines.update((lines) => [
      ...lines,
      { productId: product.id, name: product.name, price: product.price, stock: product.stock, quantity },
    ]);
  }

  /** Searching a product again brings its current stock and price: the line takes them. */
  private refreshLine(line: OrderLine, product: ProductListItemDto): void {
    line.quantity.setValidators([
      Validators.required,
      Validators.min(1),
      Validators.max(product.stock),
      wholeNumber,
    ]);
    line.quantity.updateValueAndValidity(); // also clears the server error of the line
    line.quantity.markAsTouched();

    this.lines.update((lines) =>
      lines.map((l) =>
        l.productId === product.id ? { ...l, name: product.name, price: product.price, stock: product.stock } : l,
      ),
    );
    this.clearLineError(product.id);
  }

  protected remove(line: OrderLine): void {
    confirm(this.dialog, {
      title: 'Quitar producto',
      message: `¿Quitar "${line.name}" de la orden?`,
    })
      .pipe(filter(Boolean))
      .subscribe(() => {
        this.lines.update((lines) => lines.filter((l) => l.productId !== line.productId));
        this.clearLineError(line.productId);
      });
  }

  protected register(): void {
    const lines = this.lines();
    if (lines.length === 0) {
      return;
    }

    if (lines.some((line) => line.quantity.invalid)) {
      lines.forEach((line) => line.quantity.markAsTouched());
      return;
    }

    confirm(this.dialog, {
      title: 'Registrar orden',
      message: `¿Registrar la orden con ${lines.length} ${lines.length === 1 ? 'producto' : 'productos'} por un total referencial de S/ ${this.total().toFixed(2)}?`,
    })
      .pipe(filter(Boolean))
      .subscribe(() => this.submit());
  }

  private submit(): void {
    this.saving.set(true);
    this.lineErrors.set({});
    this.conflict.set(false);

    const items = this.lines().map((line) => ({
      productId: line.productId,
      quantity: line.quantity.value!,
    }));

    this.ordersApi.create({ items }).subscribe({
      next: (order) => {
        this.toast.success('Orden registrada.');
        void this.router.navigate(['/orders', order.id]);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.showError(error);
      },
    });
  }

  /** The lines are never cleared: the user fixes them and tries again. */
  private showError(error: unknown): void {
    const problem = toProblem(error);

    if (error instanceof HttpErrorResponse && error.status === 503 && problem) {
      this.toast.error('Servicio no disponible, intenta en unos minutos.');
      return;
    }

    if (!isContextError(error) || !problem) {
      return; // The interceptor already warned the user.
    }

    if (error.status !== 409) {
      const messages = Object.values(problem.errors ?? {}).flat();
      this.toast.error([problem.title, ...messages].join(' '));
      return;
    }

    this.conflict.set(true);
    const perLine: Record<number, string[]> = {};
    const general: string[] = [];

    for (const [key, messages] of Object.entries(problem.errors ?? {})) {
      const productId = productIdOf(key);
      if (productId !== null && this.lines().some((line) => line.productId === productId)) {
        perLine[productId] = [...(perLine[productId] ?? []), ...messages];
      } else {
        general.push(...messages);
      }
    }

    this.lineErrors.set(perLine);
    // Without per-product errors (for example when the stock changed while saving) the title says it.
    if (Object.keys(perLine).length === 0 || general.length > 0) {
      this.toast.error(general.length > 0 ? general.join(' ') : problem.title);
    }
  }

  /** The user acted on a line. The notice goes away when no line has a server error left. */
  private clearLineError(productId: number): void {
    this.lineErrors.update(({ [productId]: _removed, ...rest }) => rest);
    if (Object.keys(this.lineErrors()).length === 0) {
      this.conflict.set(false);
    }
  }

  /** A product that is already in the order is not added twice: its quantity gets the focus. */
  private focusLine(productId: number): void {
    clearTimeout(this.highlightTimer);
    this.highlighted.set(productId);
    this.highlightTimer = setTimeout(() => this.highlighted.set(null), HIGHLIGHT_MS);

    this.host.nativeElement
      .querySelector<HTMLInputElement>(`input[data-line="${productId}"]`)
      ?.focus();
  }

  private round(value: number): number {
    return Math.round(value * 100) / 100;
  }
}
