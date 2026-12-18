import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { applyServerErrors, problemMessage } from '../../core/http/problem-details';

@Component({
  selector: 'app-login',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  template: `
    <main class="login-page">
      <mat-card class="login-card">
        <mat-card-header>
          <mat-card-title>Catálogo y órdenes</mat-card-title>
          <mat-card-subtitle>Inicia sesión para continuar</mat-card-subtitle>
        </mat-card-header>

        <mat-card-content>
          @if (expired) {
            <p class="notice" role="status">Sesión expirada. Inicia sesión nuevamente.</p>
          }
          @if (error()) {
            <p class="error" role="alert">{{ error() }}</p>
          }

          <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
            <mat-form-field appearance="outline">
              <mat-label>Usuario</mat-label>
              <input
                matInput
                #userNameInput
                formControlName="userName"
                autocomplete="username"
              />
              @if (form.controls.userName.hasError('required')) {
                <mat-error>El usuario es obligatorio.</mat-error>
              } @else if (form.controls.userName.hasError('server')) {
                <mat-error>{{ form.controls.userName.getError('server') }}</mat-error>
              }
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>Contraseña</mat-label>
              <input
                matInput
                type="password"
                formControlName="password"
                autocomplete="current-password"
              />
              @if (form.controls.password.hasError('required')) {
                <mat-error>La contraseña es obligatoria.</mat-error>
              } @else if (form.controls.password.hasError('server')) {
                <mat-error>{{ form.controls.password.getError('server') }}</mat-error>
              }
            </mat-form-field>

            <button mat-flat-button type="submit" [disabled]="loading()">
              @if (loading()) {
                <mat-spinner diameter="20" />
              } @else {
                Ingresar
              }
            </button>
          </form>
        </mat-card-content>
      </mat-card>
    </main>
  `,
  styles: `
    .login-page {
      display: grid;
      place-items: center;
      min-height: 100%;
      padding: 16px;
    }
    .login-card {
      width: 100%;
      max-width: 400px;
      padding: 16px;
    }
    form {
      display: flex;
      flex-direction: column;
      gap: 8px;
      margin-top: 16px;
    }
    button[type='submit'] {
      height: 44px;
    }
    .notice,
    .error {
      margin: 16px 0 0;
      padding: 8px 12px;
      border-radius: 8px;
    }
    .notice {
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
    }
    .error {
      background: var(--mat-sys-error-container);
      color: var(--mat-sys-on-error-container);
    }
  `,
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    userName: ['', Validators.required],
    password: ['', Validators.required],
  });
  protected readonly loading = signal(false);
  protected readonly error = signal('');
  protected readonly expired = inject(ActivatedRoute).snapshot.queryParamMap.has('expired');

  private readonly userNameInput = viewChild<ElementRef<HTMLInputElement>>('userNameInput');

  constructor() {
    afterNextRender(() => this.userNameInput()?.nativeElement.focus());
  }

  protected submit(): void {
    this.error.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.form.disable();
    const { userName, password } = this.form.getRawValue();

    this.auth.login(userName.trim(), password).subscribe({
      next: () => void this.router.navigate(['/products']),
      error: (error: unknown) => {
        this.loading.set(false);
        this.form.enable();

        const errors = error instanceof HttpErrorResponse && error.status === 400
          ? error.error?.errors
          : undefined;
        const unmatched = applyServerErrors(this.form, errors);

        // The 0 and 5xx without ProblemDetails already show a toast.
        if (error instanceof HttpErrorResponse && error.status !== 0 && error.status < 500) {
          this.error.set(
            unmatched.length ? unmatched.join(' ') : problemMessage(error, 'No se pudo iniciar sesión.'),
          );
        }
      },
    });
  }
}
