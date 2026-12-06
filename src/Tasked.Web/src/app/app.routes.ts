import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';

/** TR-F09: everything lazy-loaded; guests get /login and /register, the rest sits in the app shell. */
export const routes: Routes = [
  // First: the empty-path auth route below would otherwise swallow the root URL (none of its children match '').
  { path: '', pathMatch: 'full', redirectTo: 'tasks' },
  { path: '', loadChildren: () => import('./features/auth/auth.routes').then((m) => m.authRoutes) },
  {
    path: '',
    loadComponent: () => import('./core/layout/app-shell.component').then((m) => m.AppShell),
    children: [
      {
        path: 'tasks',
        canActivate: [authGuard],
        loadChildren: () => import('./features/tasks/tasks.routes').then((m) => m.tasksRoutes),
      },
      {
        path: '**',
        title: 'Not found · Tasked',
        loadComponent: () => import('./core/layout/not-found.page').then((m) => m.NotFoundPage),
      },
    ],
  },
];
