import { Component, ElementRef, afterNextRender, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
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
import {
  BehaviorSubject,
  Observable,
  catchError,
  filter,
  of,
  switchMap,
  tap,
} from 'rxjs';
import { CategoriesApiService } from '../../core/api/categories-api.service';
import { AuthService } from '../../core/auth/auth.service';
import { isContextError, problemMessage } from '../../core/http/problem-details';
import { CategoryDto, PagedResult } from '../../core/models/api.models';
import { confirm } from '../../shared/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/empty-state/empty-state.component';
import { StatusChipComponent } from '../../shared/status-chip/status-chip.component';
import { ToastService } from '../../shared/toast.service';
import { CategoryFormDialogComponent } from './category-form-dialog.component';

type StatusFilter = 'all' | 'active' | 'inactive';

@Component({
  selector: 'app-categories',
  imports: [
    ReactiveFormsModule,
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
      <h1>Categorías</h1>
    </header>

    <form class="filters" aria-label="Filtros" [formGroup]="filters" (ngSubmit)="search()">
      <mat-form-field appearance="outline">
        <mat-label>Nombre</mat-label>
        <input matInput #firstField formControlName="name" autocomplete="off" />
      </mat-form-field>

      <mat-form-field appearance="outline">
        <mat-label>Estado</mat-label>
        <mat-select formControlName="status">
          <mat-option value="all">Todas</mat-option>
          <mat-option value="active">Activas</mat-option>
          <mat-option value="inactive">Inactivas</mat-option>
        </mat-select>
      </mat-form-field>

      <button mat-flat-button type="submit" class="search-button">
        <mat-icon>search</mat-icon>
        Buscar
      </button>
      @if (isAdmin()) {
        <button mat-stroked-button type="button" class="new-button" (click)="openForm()">
          <mat-icon>add</mat-icon>
          Nueva categoría
        </button>
      }
    </form>

    @if (loading()) {
      <mat-progress-bar mode="indeterminate" aria-label="Cargando categorías" />
    }

    @if (!loading() && items().length === 0) {
      <app-empty-state message="No hay categorías con esos filtros" />
    } @else {
      <div class="table-wrapper">
        <table mat-table [dataSource]="items()">
          <ng-container matColumnDef="name">
            <th mat-header-cell *matHeaderCellDef>Nombre</th>
            <td mat-cell *matCellDef="let category">{{ category.name }}</td>
          </ng-container>

          <ng-container matColumnDef="status">
            <th mat-header-cell *matHeaderCellDef>Estado</th>
            <td mat-cell *matCellDef="let category">
              <app-status-chip
                [label]="category.isActive ? 'Activa' : 'Inactiva'"
                [tone]="category.isActive ? 'success' : 'neutral'"
              />
            </td>
          </ng-container>

          <ng-container matColumnDef="activeProductCount">
            <th mat-header-cell *matHeaderCellDef>Productos activos</th>
            <td mat-cell *matCellDef="let category">{{ category.activeProductCount }}</td>
          </ng-container>

          <ng-container matColumnDef="actions">
            <th mat-header-cell *matHeaderCellDef>Acciones</th>
            <td mat-cell *matCellDef="let category">
              <button
                mat-icon-button
                type="button"
                class="action-edit"
                matTooltip="Editar"
                [attr.aria-label]="'Editar ' + category.name"
                (click)="openForm(category)"
              >
                <mat-icon>edit</mat-icon>
              </button>
              <button
                mat-icon-button
                type="button"
                [class.action-deactivate]="category.isActive"
                [class.action-activate]="!category.isActive"
                [matTooltip]="category.isActive ? 'Desactivar' : 'Activar'"
                [attr.aria-label]="(category.isActive ? 'Desactivar ' : 'Activar ') + category.name"
                (click)="toggle(category)"
              >
                <mat-icon>{{ category.isActive ? 'block' : 'check_circle' }}</mat-icon>
              </button>
            </td>
          </ng-container>

          <tr mat-header-row *matHeaderRowDef="columns()"></tr>
          <tr mat-row *matRowDef="let row; columns: columns()"></tr>
        </table>
      </div>
    }

    <mat-paginator
      [length]="total()"
      [pageIndex]="page()"
      [pageSize]="pageSize()"
      [pageSizeOptions]="[10, 25, 50]"
      showFirstLastButtons
      (page)="onPage($event)"
    />
  `,
})
export class CategoriesComponent {
  private readonly api = inject(CategoriesApiService);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);

  protected readonly isAdmin = inject(AuthService).isAdmin;
  // The form group is what makes (ngSubmit) work: without it the browser would reload the page.
  protected readonly filters = new FormGroup({
    name: new FormControl('', { nonNullable: true }),
    status: new FormControl<StatusFilter>('all', { nonNullable: true }),
  });

  protected readonly items = signal<CategoryDto[]>([]);
  protected readonly total = signal(0);
  protected readonly loading = signal(false);
  protected readonly page = signal(0); // 0-based, like the paginator
  protected readonly pageSize = signal(10);

  // The Operador sees no actions.
  protected readonly columns = computed(() =>
    this.isAdmin()
      ? ['name', 'status', 'activeProductCount', 'actions']
      : ['name', 'status', 'activeProductCount'],
  );

  private readonly firstField = viewChild<ElementRef<HTMLInputElement>>('firstField');

  private readonly refresh$ = new BehaviorSubject<void>(undefined);

  // Filters of the last search. The fields of the form can change without searching; paging and
  // refreshes after an action keep using these.
  private applied: { name: string; status: StatusFilter } = { name: '', status: 'all' };

  constructor() {
    afterNextRender(() => this.firstField()?.nativeElement.focus());
    // Every refresh cancels the previous request, so an old answer never overwrites a newer one.
    this.refresh$
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap(() => this.load()),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (!result) {
          return;
        }
        // The last row of the last page was removed by the filter: go back one page.
        if (result.items.length === 0 && this.page() > 0) {
          this.page.update((page) => page - 1);
          this.refresh$.next();
          return;
        }
        this.items.set(result.items);
        this.total.set(result.totalCount);
      });

  }

  /** The filters apply only when the user presses "Buscar" (or Enter in the name field). */
  protected search(): void {
    const { name, status } = this.filters.getRawValue();
    this.applied = { name: name.trim(), status };
    this.page.set(0);
    this.refresh$.next();
  }

  protected onPage(event: PageEvent): void {
    this.page.set(event.pageIndex);
    this.pageSize.set(event.pageSize);
    this.refresh$.next();
  }

  protected openForm(category?: CategoryDto): void {
    this.dialog
      .open<CategoryFormDialogComponent, CategoryDto | null, CategoryDto>(CategoryFormDialogComponent, {
        data: category ?? null,
        width: '440px',
      })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.toast.success(category ? 'Categoría actualizada.' : 'Categoría creada.');
          this.refresh$.next();
        }
      });
  }

  protected toggle(category: CategoryDto): void {
    const deactivate = category.isActive;

    confirm(this.dialog, {
      title: deactivate ? 'Desactivar categoría' : 'Activar categoría',
      message: this.confirmMessage(category),
    })
      .pipe(
        filter(Boolean),
        switchMap(() =>
          deactivate ? this.api.deactivate(category.id) : this.api.activate(category.id),
        ),
      )
      .subscribe({
        next: () => {
          this.toast.success(deactivate ? 'Categoría desactivada.' : 'Categoría activada.');
          this.refresh$.next();
        },
        error: (error: unknown) => {
          // The 409 (products still active) and the 404 come with the message of the backend.
          if (isContextError(error)) {
            this.toast.error(problemMessage(error, 'No se pudo completar la acción.'));
            this.refresh$.next();
          }
        },
      });
  }

  private confirmMessage(category: CategoryDto): string {
    if (!category.isActive) {
      return `¿Activar la categoría "${category.name}"?`;
    }

    const count = category.activeProductCount;
    const warning =
      count === 0
        ? ''
        : count === 1
          ? ' Tiene 1 producto activo: mientras siga activo, el sistema no permitirá desactivarla.'
          : ` Tiene ${count} productos activos: mientras sigan activos, el sistema no permitirá desactivarla.`;

    return `¿Desactivar la categoría "${category.name}"?${warning}`;
  }

  private load(): Observable<PagedResult<CategoryDto> | null> {
    const { name, status } = this.applied;

    return this.api
      .list({
        name: name || undefined,
        isActive: status === 'all' ? undefined : status === 'active',
        page: this.page() + 1,
        pageSize: this.pageSize(),
      })
      .pipe(catchError(() => of(null)));
  }
}
