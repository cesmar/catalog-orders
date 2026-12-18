import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth/auth.guard';
import { ShellComponent } from './layout/shell.component';

// Screens of sections B to D are still placeholders; each section replaces its own.
const placeholder = () =>
  import('./shared/placeholder/placeholder.component').then((m) => m.PlaceholderComponent);

export const routes: Routes = [
  {
    path: 'login',
    title: 'Iniciar sesión',
    loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent),
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'products' },
      { path: 'products', title: 'Productos', loadComponent: placeholder },
      { path: 'products/new', title: 'Nuevo producto', canActivate: [adminGuard], loadComponent: placeholder },
      {
        path: 'categories',
        title: 'Categorías',
        loadComponent: () =>
          import('./features/categories/categories.component').then((m) => m.CategoriesComponent),
      },
      { path: 'orders/new', title: 'Nueva orden', loadComponent: placeholder },
      { path: 'orders', title: 'Historial de órdenes', loadComponent: placeholder },
    ],
  },
  { path: '**', redirectTo: '' },
];
