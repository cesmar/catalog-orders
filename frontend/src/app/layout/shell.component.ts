import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../core/auth/auth.service';

interface NavItem {
  label: string;
  icon: string;
  link: string;
}

/** Toolbar with the user, side menu and the place where each screen is shown. */
@Component({
  selector: 'app-shell',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatSidenavModule,
    MatListModule,
    MatIconModule,
    MatButtonModule,
  ],
  template: `
    <mat-toolbar class="toolbar">
      <button mat-icon-button type="button" aria-label="Abrir o cerrar el menú" (click)="toggleMenu()">
        <mat-icon>menu</mat-icon>
      </button>
      <span class="title">Catálogo y órdenes</span>
      <span class="spacer"></span>

      @if (auth.user(); as user) {
        <span class="user">
          <strong>{{ user.fullName }}</strong>
          <small>{{ user.role }}</small>
        </span>
      }
      <button mat-button type="button" (click)="auth.logout()">
        <mat-icon>logout</mat-icon>
        Cerrar sesión
      </button>
    </mat-toolbar>

    <mat-sidenav-container class="container">
      <mat-sidenav
        [mode]="isHandset() ? 'over' : 'side'"
        [opened]="menuOpen()"
        (closedStart)="menuOpen.set(false)"
      >
        <mat-nav-list>
          @for (item of items; track item.link) {
            <a
              mat-list-item
              [routerLink]="item.link"
              routerLinkActive
              #active="routerLinkActive"
              [routerLinkActiveOptions]="{ exact: item.link === '/orders' }"
              [activated]="active.isActive"
              (click)="closeOnHandset()"
            >
              <mat-icon matListItemIcon>{{ item.icon }}</mat-icon>
              <span matListItemTitle>{{ item.label }}</span>
            </a>
          }
        </mat-nav-list>
      </mat-sidenav>

      <mat-sidenav-content class="content">
        <router-outlet />
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      height: 100%;
    }
    .toolbar {
      flex: none;
      background: var(--mat-sys-primary);
      color: var(--mat-sys-on-primary);
    }
    .toolbar .title {
      margin-left: 8px;
    }
    .spacer {
      flex: 1;
    }
    .user {
      display: flex;
      flex-direction: column;
      align-items: flex-end;
      margin-right: 16px;
      line-height: 1.2;
    }
    .user small {
      opacity: 0.85;
    }
    .container {
      flex: 1;
    }
    mat-sidenav {
      width: 240px;
    }
    .content {
      padding: 24px;
    }
  `,
})
export class ShellComponent {
  protected readonly auth = inject(AuthService);

  protected readonly items: NavItem[] = [
    { label: 'Productos', icon: 'inventory_2', link: '/products' },
    { label: 'Categorías', icon: 'category', link: '/categories' },
    { label: 'Nueva orden', icon: 'add_shopping_cart', link: '/orders/new' },
    { label: 'Historial', icon: 'receipt_long', link: '/orders' },
  ];

  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe(Breakpoints.Handset)
      .pipe(map((result) => result.matches)),
    { initialValue: false },
  );
  // On a phone the menu starts closed.
  protected readonly menuOpen = signal(!this.isHandset());

  protected toggleMenu(): void {
    this.menuOpen.update((open) => !open);
  }

  protected closeOnHandset(): void {
    if (this.isHandset()) {
      this.menuOpen.set(false);
    }
  }
}
