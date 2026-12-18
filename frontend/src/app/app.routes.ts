import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth/auth.guard';
import { ShellComponent } from './layout/shell.component';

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
      {
        path: 'products',
        title: 'Productos',
        loadComponent: () =>
          import('./features/products/product-list.component').then((m) => m.ProductListComponent),
      },
      {
        path: 'products/new',
        title: 'Nuevo producto',
        canActivate: [adminGuard],
        loadComponent: () =>
          import('./features/products/product-form.component').then((m) => m.ProductFormComponent),
      },
      {
        path: 'products/:id',
        title: 'Detalle del producto',
        loadComponent: () =>
          import('./features/products/product-detail.component').then(
            (m) => m.ProductDetailComponent,
          ),
      },
      {
        path: 'products/:id/edit',
        title: 'Editar producto',
        canActivate: [adminGuard],
        loadComponent: () =>
          import('./features/products/product-form.component').then((m) => m.ProductFormComponent),
      },
      {
        path: 'categories',
        title: 'Categorías',
        loadComponent: () =>
          import('./features/categories/categories.component').then((m) => m.CategoriesComponent),
      },
      {
        path: 'orders/new',
        title: 'Nueva orden',
        loadComponent: () =>
          import('./features/orders/order-form.component').then((m) => m.OrderFormComponent),
      },
      {
        path: 'orders',
        title: 'Historial de órdenes',
        loadComponent: () =>
          import('./features/orders/order-list.component').then((m) => m.OrderListComponent),
      },
      {
        path: 'orders/:id',
        title: 'Detalle de la orden',
        loadComponent: () =>
          import('./features/orders/order-detail.component').then((m) => m.OrderDetailComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
