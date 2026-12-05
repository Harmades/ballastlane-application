import { Routes } from '@angular/router';
import { guestGuard } from '../../core/auth/auth.guard';

/** Guest-only pages (TR-F09). */
export const authRoutes: Routes = [
  {
    path: 'login',
    title: 'Sign in · Tasked',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    title: 'Create account · Tasked',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/register.page').then((m) => m.RegisterPage),
  },
];
