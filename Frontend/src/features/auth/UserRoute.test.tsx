import { afterEach, describe, expect, it } from 'vitest';
import { cleanup, screen } from '@testing-library/react';
import { Routes, Route, useSearchParams } from 'react-router-dom';
import UserRoute from './UserRoute';
import { renderWithProviders } from '@/test/test-utils';

describe('UserRoute', () => {
  afterEach(cleanup);
  it('preserves a checkout coupon through the login return path', () => {
    function LoginDestination() { const [params] = useSearchParams(); return <div>{params.get('redirectTo')}</div>; }
    renderWithProviders(<Routes><Route path="/login" element={<LoginDestination />} /><Route path="/checkout" element={<UserRoute />} /></Routes>, { routerProps: { initialEntries: ['/checkout?coupon=TEST10'] } });
    expect(screen.getByText('/checkout?coupon=TEST10')).toBeInTheDocument();
  });
  it('redirects guests to the login page with return path', () => {
    renderWithProviders(
      <Routes>
        <Route path="/login" element={<div>Login Page</div>} />
        <Route path="/orders" element={<UserRoute />}>
          <Route index element={<div>Orders Page</div>} />
        </Route>
      </Routes>,
      { routerProps: { initialEntries: ['/orders'] } }
    );

    expect(screen.getByText('Login Page')).toBeInTheDocument();
  });

  it('preserves the order email destination for administrators', () => {
    renderWithProviders(
      <Routes>
        <Route path="/admin/orders/:orderId" element={<div>Admin Order Page</div>} />
        <Route path="/orders/:orderId" element={<UserRoute />}>
          <Route index element={<div>Orders Page</div>} />
        </Route>
      </Routes>,
      {
        routerProps: { initialEntries: ['/orders/4a7c4cbc-4675-43f4-ac24-a13725d245f4'] },
        preloadedState: {
          auth: {
            user: {
              userId: 'admin-1',
              email: 'admin@test.com',
              name: 'Admin',
              role: 'Admin',
            },
            token: 'admin-token',
            refreshToken: 'admin-refresh-token',
            isAuthenticated: true,
          },
        },
      }
    );

    expect(screen.getByText('Admin Order Page')).toBeInTheDocument();
  });

  it('renders protected content for authenticated customers', () => {
    renderWithProviders(
      <Routes>
        <Route path="/orders" element={<UserRoute />}>
          <Route index element={<div>Orders Page</div>} />
        </Route>
      </Routes>,
      {
        routerProps: { initialEntries: ['/orders'] },
        preloadedState: {
          auth: {
            user: {
              userId: 'user-1',
              email: 'jane@test.com',
              name: 'Jane',
              role: 'User',
            },
            token: 'user-token',
            refreshToken: 'user-refresh-token',
            isAuthenticated: true,
          },
        },
      }
    );

    expect(screen.getByText('Orders Page')).toBeInTheDocument();
  });
});
