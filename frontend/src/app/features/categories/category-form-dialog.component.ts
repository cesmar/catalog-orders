import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { filter } from 'rxjs';
import { CategoriesApiService } from '../../core/api/categories-api.service';
import { applyServerErrors, isContextError, toProblem } from '../../core/http/problem-details';
import { CategoryDto } from '../../core/models/api.models';
import { confirm } from '../../shared/confirm-dialog/confirm-dialog.component';
import { ToastService } from '../../shared/toast.service';

/** Same length as Cat.Category.Name. */
const NAME_MAX_LENGTH = 100;
const DUPLICATE_NAME_CODE = 'category.duplicate-name';

/** The API rejects names that start or end with spaces. */
function noEdgeSpaces(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value;
  return value && value !== value.trim() ? { edgeSpaces: true } : null;
}

/** Creates a category (data null) or edits the one it receives. Closes with the saved category. */
@Component({
  selector: 'app-category-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  template: `
    <h2 mat-dialog-title>{{ category ? 'Editar categoría' : 'Nueva categoría' }}</h2>

    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content>
        <mat-form-field appearance="outline" class="full-width">
          <mat-label>Nombre</mat-label>
          <input matInput formControlName="name" [maxlength]="maxLength + 20" autocomplete="off" />
          <mat-hint align="end">{{ form.controls.name.value.length }} / {{ maxLength }}</mat-hint>
          @if (form.controls.name.hasError('required')) {
            <mat-error>El nombre es obligatorio.</mat-error>
          } @else if (form.controls.name.hasError('edgeSpaces')) {
            <mat-error>El nombre no puede empezar ni terminar con espacios.</mat-error>
          } @else if (form.controls.name.hasError('maxlength')) {
            <mat-error>El nombre no puede superar {{ maxLength }} caracteres.</mat-error>
          } @else if (form.controls.name.hasError('server')) {
            <mat-error>{{ form.controls.name.getError('server') }}</mat-error>
          }
        </mat-form-field>
      </mat-dialog-content>

      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="saving()">Cancelar</button>
        <button mat-flat-button type="submit" [disabled]="saving()">
          @if (saving()) {
            <mat-spinner diameter="20" />
          } @else {
            Guardar
          }
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .full-width {
      width: 100%;
    }
  `,
})
export class CategoryFormDialogComponent {
  protected readonly category = inject<CategoryDto | null>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CategoryFormDialogComponent, CategoryDto>>(MatDialogRef);
  private readonly api = inject(CategoriesApiService);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);

  protected readonly maxLength = NAME_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: [
      this.category?.name ?? '',
      [Validators.required, Validators.maxLength(NAME_MAX_LENGTH), noEdgeSpaces],
    ],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { name } = this.form.getRawValue();
    confirm(this.dialog, {
      title: this.category ? 'Guardar cambios' : 'Crear categoría',
      message: this.category
        ? `¿Guardar los cambios de la categoría "${name}"?`
        : `¿Crear la categoría "${name}"?`,
    })
      .pipe(filter(Boolean))
      .subscribe(() => this.submit(name));
  }

  private submit(name: string): void {
    this.saving.set(true);
    this.form.disable();

    const request = this.category
      ? this.api.update(this.category.id, name)
      : this.api.create(name);

    request.subscribe({
      next: (saved) => this.dialogRef.close(saved),
      error: (error: unknown) => {
        this.saving.set(false);
        this.form.enable();

        if (!isContextError(error)) {
          return; // The interceptor already warned the user.
        }

        const problem = toProblem(error);
        if (error.status === 409 && problem?.code === DUPLICATE_NAME_CODE) {
          // A repeated name is fixed in the field, so the dialog stays open.
          this.form.controls.name.setErrors({ server: problem.title });
          this.form.controls.name.markAsTouched();
        } else if (error.status === 400) {
          const unmatched = applyServerErrors(this.form, problem?.errors);
          if (unmatched.length) {
            this.toast.error(unmatched.join(' '));
          }
        } else if (problem) {
          this.toast.error(problem.title);
        }
      },
    });
  }
}
