import { Routes } from '@angular/router';
import { authGuard } from '@core/auth/auth.guard';
import { resumeGuard, stepGuard } from '@core/auth/step.guard';
import { checkGuard } from './features/check/check.guard';

const step = (name: string, load: () => Promise<unknown>) => ({
  path: name,
  canActivate: [stepGuard],
  data: { step: name },
  loadComponent: load as never,
});

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./features/home/home.page').then((m) => m.HomePage),
  },
  {
    path: 'how-it-works',
    loadComponent: () =>
      import('./features/how-it-works/how-it-works.page').then((m) => m.HowItWorksPage),
  },
  { path: 'instructions', pathMatch: 'full', redirectTo: 'how-it-works' },
  { path: 'check', pathMatch: 'full', redirectTo: 'check/begin' },
  {
    path: 'check/w2',
    loadComponent: () => import('./features/check/check-w2.page').then((m) => m.CheckW2Page),
  },
  {
    path: 'check/:screen',
    canActivate: [checkGuard],
    loadComponent: () => import('./features/check/check.page').then((m) => m.CheckPage),
  },
  {
    path: 'start',
    canActivate: [authGuard],
    loadComponent: () => import('./features/start/start.page').then((m) => m.StartPage),
  },
  {
    path: 'sign-up',
    loadComponent: () => import('./features/auth/sign-up.page').then((m) => m.SignUpPage),
  },
  {
    path: 'sign-in',
    loadComponent: () => import('./features/auth/sign-in.page').then((m) => m.SignInPage),
  },
  {
    path: 'reset-password',
    loadComponent: () =>
      import('./features/auth/reset-password.page').then((m) => m.ResetPasswordPage),
  },
  {
    path: 'import',
    canActivate: [authGuard],
    loadComponent: () => import('./features/import/import-w2.page').then((m) => m.ImportW2Page),
  },
  {
    path: 'returns',
    canActivate: [authGuard],
    loadComponent: () => import('./features/returns/returns.page').then((m) => m.ReturnsPage),
  },
  {
    path: 'return/:taxReturnId',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/return/return-shell.component').then((m) => m.ReturnShell),
    children: [
      step('fit', () => import('./features/return/steps/fit.step').then((m) => m.FitStep)),
      step('household', () =>
        import('./features/return/steps/household.step').then((m) => m.HouseholdStep),
      ),
      step('status', () => import('./features/return/steps/status.step').then((m) => m.StatusStep)),
      step('w2', () => import('./features/return/steps/w2.step').then((m) => m.W2Step)),
      step('income', () => import('./features/return/steps/income.step').then((m) => m.IncomeStep)),
      step('hsa', () => import('./features/return/steps/hsa.step').then((m) => m.HsaStep)),
      step('savings', () =>
        import('./features/return/steps/savings.step').then((m) => m.SavingsStep),
      ),
      step('credits', () =>
        import('./features/return/steps/credits.step').then((m) => m.CreditsStep),
      ),
      step('extras', () => import('./features/return/steps/extras.step').then((m) => m.ExtrasStep)),
      step('review', () => import('./features/return/steps/review.step').then((m) => m.ReviewStep)),
      step('print', () => import('./features/return/steps/print.step').then((m) => m.PrintStep)),
      { path: '', pathMatch: 'full', canActivate: [resumeGuard], children: [] },
    ],
  },
  { path: '**', redirectTo: '' },
];
