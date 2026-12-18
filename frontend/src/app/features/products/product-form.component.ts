import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, filter, forkJoin, map, of } from 'rxjs';
import { CategoriesApiService } from '../../core/api/categories-api.service';
import { ProductsApiService } from '../../core/api/products-api.service';
import { applyServerErrors, isContextError, toProblem } from '../../core/http/problem-details';
import { ProductDetailDto, SaveProductRequest } from '../../core/models/api.models';
import { confirm } from '../../shared/confirm-dialog/confirm-dialog.component';
import { ToastService } from '../../shared/toast.service';

// Same lengths as Cat.Product.
const NAME_MAX_LENGTH = 150;
const DESCRIPTION_MAX_LENGTH = 500;

/** The API rejects names that start or end with spaces. */
function noEdgeSpaces(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value;
  return value && value !== value.trim() ? { edgeSpaces: true } : null;
}

function maxTwoDecimals(control: AbstractControl<number | null>): ValidationErrors | null {
  const value = control.value;
  return value === null || /^\d+(\.\d{1,2})?$/.test(String(value)) ? null : { decimals: true };
}

function wholeNumber(control: AbstractControl<number | null>): ValidationErrors | null {
  const value = control.value;
  return value === null || Number.isInteger(value) ? null : { integer: true };
}

interface CategoryOption {
  id: number;
  name: string;
}

/** Creates a product (route products/new) or edits one (route products/:id/edit). */
@Component({
  selector: 'app-product-form',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  template: `
    <header class="page-header">
      <h1>{{ productId ? 'Editar producto' : 'Nuevo producto' }}</h1>
    </header>

    @if (loading()) {
      <mat-progress-bar mode="indeterminate" aria-label="Cargando datos" />
    }

    <mat-card>
      <mat-card-content>
        <form [formGroup]="form" (ngSubmit)="save()" novalidate>
          <mat-form-field appearance="outline">
            <mat-label>Nombre</mat-label>
            <input
              matInput
              #firstField
              formControlName="name"
              autocomplete="off"
              [maxlength]="nameMaxLength"
            />
            <mat-hint align="end">{{ form.controls.name.value.length }} / {{ nameMaxLength }}</mat-hint>
            @if (form.controls.name.hasError('required')) {
              <mat-error>El nombre es obligatorio.</mat-error>
            } @else if (form.controls.name.hasError('edgeSpaces')) {
              <mat-error>El nombre no puede empezar ni terminar con espacios.</mat-error>
            } @else if (form.controls.name.hasError('maxlength')) {
              <mat-error>El nombre no puede superar {{ nameMaxLength }} caracteres.</mat-error>
            } @else if (form.controls.name.hasError('server')) {
              <mat-error>{{ form.controls.name.getError('server') }}</mat-error>
            }
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Descripción</mat-label>
            <textarea
              matInput
              formControlName="description"
              rows="3"
              [maxlength]="descriptionMaxLength"
            ></textarea>
            <mat-hint align="end">
              {{ form.controls.description.value.length }} / {{ descriptionMaxLength }}
            </mat-hint>
            @if (form.controls.description.hasError('maxlength')) {
              <mat-error>
                La descripción no puede superar {{ descriptionMaxLength }} caracteres.
              </mat-error>
            } @else if (form.controls.description.hasError('server')) {
              <mat-error>{{ form.controls.description.getError('server') }}</mat-error>
            }
          </mat-form-field>

          <div class="row">
            <mat-form-field appearance="outline">
              <mat-label>Precio (S/)</mat-label>
              <input matInput type="number" step="0.01" min="0" formControlName="price" />
              @if (form.controls.price.hasError('required')) {
                <mat-error>El precio es obligatorio.</mat-error>
              } @else if (form.controls.price.hasError('min')) {
                <mat-error>El precio debe ser mayor a 0.</mat-error>
              } @else if (form.controls.price.hasError('decimals')) {
                <mat-error>El precio admite como máximo 2 decimales.</mat-error>
              } @else if (form.controls.price.hasError('server')) {
                <mat-error>{{ form.controls.price.getError('server') }}</mat-error>
              }
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>Stock</mat-label>
              <input matInput type="number" step="1" min="0" formControlName="stock" />
              @if (form.controls.stock.hasError('required')) {
                <mat-error>El stock es obligatorio.</mat-error>
              } @else if (form.controls.stock.hasError('min')) {
                <mat-error>El stock no puede ser negativo.</mat-error>
              } @else if (form.controls.stock.hasError('integer')) {
                <mat-error>El stock debe ser un número entero.</mat-error>
              } @else if (form.controls.stock.hasError('server')) {
                <mat-error>{{ form.controls.stock.getError('server') }}</mat-error>
              }
            </mat-form-field>
          </div>

          <mat-form-field appearance="outline">
            <mat-label>Categoría</mat-label>
            <mat-select formControlName="categoryId">
              @for (category of categories(); track category.id) {
                <mat-option [value]="category.id">
                  {{ category.name }}
                </mat-option>
              }
            </mat-select>
            @if (form.controls.categoryId.hasError('required')) {
              <mat-error>La categoría es obligatoria.</mat-error>
            } @else if (form.controls.categoryId.hasError('server')) {
              <mat-error>{{ form.controls.categoryId.getError('server') }}</mat-error>
            }
          </mat-form-field>

          <div class="actions">
            <a mat-button [routerLink]="cancelLink">Cancelar</a>
            <button mat-flat-button type="submit" [disabled]="saving() || loading()">
              @if (saving()) {
                <mat-spinner diameter="20" />
              } @else {
                Guardar
              }
            </button>
          </div>
        </form>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    mat-card {
      max-width: 640px;
    }
    form {
      display: flex;
      flex-direction: column;
      gap: 8px;
      padding-top: 16px;
    }
    .row {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 16px;
    }
    .actions {
      display: flex;
      justify-content: flex-end;
      gap: 8px;
    }
  `,
})
export class ProductFormComponent {
  private readonly api = inject(ProductsApiService);
  private readonly categoriesApi = inject(CategoriesApiService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);

  protected readonly nameMaxLength = NAME_MAX_LENGTH;
  protected readonly descriptionMaxLength = DESCRIPTION_MAX_LENGTH;

  /** Null when creating. */
  protected readonly productId: number | null = Number(
    inject(ActivatedRoute).snapshot.paramMap.get('id'),
  ) || null;
  protected readonly cancelLink = this.productId ? ['/products', this.productId] : ['/products'];

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly categories = signal<CategoryOption[]>([]);

  protected readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(NAME_MAX_LENGTH), noEdgeSpaces],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(DESCRIPTION_MAX_LENGTH)],
    }),
    price: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0.01),
      maxTwoDecimals,
    ]),
    stock: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0),
      wholeNumber,
    ]),
    categoryId: new FormControl<number | null>(null, [Validators.required]),
  });

  private readonly firstField = viewChild<ElementRef<HTMLInputElement>>('firstField');

  constructor() {
    this.form.disable();
    this.loadData();
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const request = {
      name: value.name,
      description: value.description.trim() || null,
      price: value.price!,
      stock: value.stock!,
      categoryId: value.categoryId!,
    };
    confirm(this.dialog, {
      title: this.productId ? 'Guardar cambios' : 'Crear producto',
      message: this.productId
        ? `¿Guardar los cambios del producto "${request.name}"?`
        : `¿Crear el producto "${request.name}"?`,
    })
      .pipe(filter(Boolean))
      .subscribe(() => this.submit(request));
  }

  private submit(request: SaveProductRequest): void {
    this.saving.set(true);
    this.form.disable();

    const call$ = this.productId
      ? this.api.update(this.productId, request)
      : this.api.create(request);

    call$.subscribe({
      next: (saved) => {
        this.toast.success(this.productId ? 'Producto actualizado.' : 'Producto creado.');
        void this.router.navigate(['/products', saved.id]);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.form.enable();

        if (!isContextError(error)) {
          return; // The interceptor already warned the user.
        }

        const problem = toProblem(error);
        if (error.status === 400) {
          const unmatched = applyServerErrors(this.form, problem?.errors);
          if (unmatched.length) {
            this.toast.error(unmatched.join(' '));
          }
        } else if (problem) {
          // 409: the category is inactive. 404: the product no longer exists.
          this.toast.error(problem.title);
        }
      },
    });
  }

  private loadData(): void {
    const product$: Observable<ProductDetailDto | null> = this.productId
      ? this.api.get(this.productId)
      : of(null);

    forkJoin({
      product: product$,
      categories: this.categoriesApi.list({ isActive: true, page: 1, pageSize: 50 }),
    })
      .pipe(
        map(({ product, categories }) => {
          return { product, options: categories.items };
        }),
      )
      .subscribe({
        next: ({ product, options }) => {
          this.categories.set(options);
          if (product) {
            this.form.patchValue({
              name: product.name,
              description: product.description ?? '',
              price: product.price,
              stock: product.stock,
              // If its category is inactive the user must pick an active one.
              categoryId: options.some((c) => c.id === product.categoryId) ? product.categoryId : null,
            });
          }
          this.form.enable();
          this.loading.set(false);
          // The field is disabled while the data loads, so it takes the focus only now.
          this.firstField()?.nativeElement.focus();
        },
        error: (error: unknown) => {
          this.loading.set(false);
          if (isContextError(error)) {
            // The product does not exist (404).
            this.toast.error(toProblem(error)?.title ?? 'No se pudo cargar el producto.');
            void this.router.navigate(['/products']);
          }
        },
      });
  }
}
