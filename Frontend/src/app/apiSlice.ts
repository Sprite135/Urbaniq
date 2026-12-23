import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react';
import { createSessionQuery } from './sessionQuery';

const baseQuery = fetchBaseQuery({
  credentials: 'include',
  baseUrl: import.meta.env.VITE_API_BASE_URL ?? '/api/v1',
  prepareHeaders: (headers, { getState }) => {
    // Break circular dependency by not importing RootState
    const state = getState() as { auth: { token: string | null } };
    const token = state.auth.token;
    if (token) {
      headers.set('authorization', `Bearer ${token}`);
    }
    return headers;
  },
});

const baseQueryWithReauth = createSessionQuery(baseQuery);

export async function endBrowserSession() {
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 8000);
  try { await fetch((import.meta.env.VITE_API_BASE_URL ?? '/api/v1') + '/Auth/revoke-token', {
    method: 'POST', credentials: 'include', signal: controller.signal,
    headers: { 'Content-Type': 'application/json' }, body: '{}'
  }); } catch { /* Local logout remains available without a connection. */ }
  finally { clearTimeout(timeout); }
}

export const apiSlice = createApi({
  reducerPath: 'api',
  baseQuery: baseQueryWithReauth,
  tagTypes: ['Product', 'Order', 'Category', 'Cart', 'User', 'Address', 'Wishlist', 'Coupon', 'Review', 'Operations'],
  refetchOnFocus: true,
  refetchOnReconnect: true,
  endpoints: () => ({}),
});
