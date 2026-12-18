import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth.guard';

export const routes: Routes = [
  {
    path: '',
    title: 'Sahl — Your Bills. One Simple Payment.',
    loadComponent: () => import('./pages/landing').then((m) => m.LandingPage),
  },
  {
    path: 'overview',
    canActivate: [authGuard],
    title: 'Sahl — Overview Dashboard',
    loadComponent: () => import('./pages/overview').then((m) => m.OverviewPage),
  },
  {
    path: 'sign-in',
    title: 'Sahl — Sign In & Account Access',
    loadComponent: () => import('./pages/sign-in').then((m) => m.SignInPage),
  },
  {
    path: 'admin/login',
    title: 'SAHL — Admin Sign In',
    loadComponent: () => import('./pages/admin-login').then((m) => m.AdminLoginPage),
  },
  {
    path: 'admin',
    canActivate: [adminGuard],
    title: 'SAHL — Operations Admin',
    loadComponent: () => import('./pages/admin').then((m) => m.AdminPage),
  },
  {
    path: 'my-wallet',
    canActivate: [authGuard],
    title: 'Sahl — My Wallet & Add Money',
    loadComponent: () => import('./pages/my-wallet').then((m) => m.MyWalletPage),
  },
  {
    path: 'pay-bills',
    canActivate: [authGuard],
    title: 'Sahl — Pay Bills',
    loadComponent: () => import('./pages/pay-bills').then((m) => m.PayBillsPage),
  },
  {
    path: 'transfers',
    canActivate: [authGuard],
    title: 'Sahl — Transfers',
    loadComponent: () => import('./pages/transfers').then((m) => m.TransfersPage),
  },
  {
    path: 'transactions',
    canActivate: [authGuard],
    title: 'Sahl — Transactions & Details',
    loadComponent: () => import('./pages/transactions').then((m) => m.TransactionsPage),
  },
  {
    path: 'notifications',
    canActivate: [authGuard],
    title: 'Sahl — Notifications',
    loadComponent: () => import('./pages/notifications').then((m) => m.NotificationsPage),
  },
  {
    path: 'help-support',
    canActivate: [authGuard],
    title: 'Sahl — Help & Support',
    loadComponent: () => import('./pages/help-support').then((m) => m.HelpSupportPage),
  },
  {
    path: 'profile-settings',
    canActivate: [authGuard],
    title: 'Sahl — Profile & Settings',
    loadComponent: () => import('./pages/profile-settings').then((m) => m.ProfileSettingsPage),
  },
  { path: '**', redirectTo: '' },
];
