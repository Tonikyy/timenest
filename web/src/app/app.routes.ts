import { NotificationsPage } from './features/notifications/notifications';
import { BookingsPage } from './features/bookings/bookings';
import { Routes } from '@angular/router';
import { PaymentsPage } from './features/business/payments';
import { PublishingPage } from './features/business/publishing';
import { BusinessPage } from './features/business/business';
import { Discovery } from './features/search/discovery';
import { AccountPage } from './features/account/account';

export const routes: Routes = [
  { path: '', title: 'Löydä oma hetkesi | TimeNest', component: Discovery },
  { path: 'notifications', title: 'Ilmoitukset | TimeNest', component: NotificationsPage },
  { path: 'bookings', title: 'Omat varaukset | TimeNest', component: BookingsPage },
  { path: 'bookings/:id', title: 'Oma hetkesi | TimeNest', component: BookingsPage },
  { path: 'account', title: 'Oma tili | TimeNest', component: AccountPage, data: { mode: 'home' } },
  {
    path: 'account/login',
    title: 'Kirjaudu sisään | TimeNest',
    component: AccountPage,
    data: { mode: 'login' },
  },
  {
    path: 'account/register',
    title: 'Luo TimeNest-tili | TimeNest',
    component: AccountPage,
    data: { mode: 'register' },
  },
  {
    path: 'account/forgot',
    title: 'Unohtuiko salasana? | TimeNest',
    component: AccountPage,
    data: { mode: 'forgot-password' },
  },
  {
    path: 'account/reset',
    title: 'Vaihda salasana | TimeNest',
    component: AccountPage,
    data: { mode: 'reset-password' },
  },
  {
    path: 'account/confirm',
    title: 'Vahvista sähköpostisi | TimeNest',
    component: AccountPage,
    data: { mode: 'confirm-email' },
  },
  {
    path: 'account/resend',
    title: 'Uusi vahvistuslinkki | TimeNest',
    component: AccountPage,
    data: { mode: 'resend-confirmation' },
  },
  { path: 'business', title: 'Yritysprofiili | TimeNest', component: BusinessPage },
  {
    path: 'business/bookings',
    title: 'Asiakasvaraukset | TimeNest',
    component: BookingsPage,
    data: { business: true },
  },
  {
    path: 'business/bookings/:id',
    title: 'Asiakasvaraus | TimeNest',
    component: BookingsPage,
    data: { business: true },
  },
  { path: 'business/payments', title: 'Maksujen käyttöönotto | TimeNest', component: PaymentsPage },
  { path: 'business/vacancies', title: 'Omat ajat | TimeNest', component: PublishingPage },
  { path: '**', redirectTo: '' },
];
