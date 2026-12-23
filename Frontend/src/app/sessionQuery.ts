import type { BaseQueryFn, FetchArgs, FetchBaseQueryError } from '@reduxjs/toolkit/query';
import { logout, setCredentials, type User } from '@/features/auth/authSlice';

type Query = BaseQueryFn<string | FetchArgs, unknown, FetchBaseQueryError>;
type Session = { token: string | null; user: { userId: string } | null };
const publicAuthRoutes = new Set(['/Auth/login', '/Auth/register', '/Auth/refresh-token', '/Auth/revoke-token', '/Auth/forgot-password', '/Auth/reset-password', '/Auth/verify-otp', '/Auth/email-verification/verify', '/Auth/phone-otp/request', '/Auth/phone-otp/verify']);
const sessionChanged = { error: { status: 'CUSTOM_ERROR' as const, error: 'La sesión cambió durante la consulta.' } };

export function createSessionQuery(baseQuery: Query): Query {
  let refreshInFlight: { token: string; promise: Promise<boolean> } | null = null;
  return async (args, api, extraOptions) => {
    const session = () => (api.getState() as { auth: Session }).auth;
    const original = session();
    const ownerChanged = () => session().user?.userId !== original.user?.userId;
    let result = await baseQuery(args, api, extraOptions);
    if (ownerChanged()) return sessionChanged;
    const path = (typeof args === 'string' ? args : args.url).split('?')[0];
    if (result.error?.status !== 401 || !original.token || publicAuthRoutes.has(path)) return result;
    if (session().token !== original.token) {
      if (!session().token) return sessionChanged;
      const retried = await baseQuery(args, api, extraOptions);
      return ownerChanged() ? sessionChanged : retried;
    }

    if (!refreshInFlight || refreshInFlight.token !== original.token) {
      const flight = { token: original.token, promise: Promise.resolve(false) };
      flight.promise = (async () => {
        const refreshed = await baseQuery({ url: '/Auth/refresh-token', method: 'POST', body: {} }, api, extraOptions);
        if (ownerChanged() || session().token !== original.token) return false;
        if (refreshed.data) {
          api.dispatch(setCredentials(refreshed.data as { accessToken: string; refreshToken: string; user: User }));
          return true;
        }
        // A temporary network/server failure does not revoke a valid browser session.
        if (refreshed.error?.status === 401 || refreshed.error?.status === 403) api.dispatch(logout());
        return false;
      })().finally(() => { if (refreshInFlight === flight) refreshInFlight = null; });
      refreshInFlight = flight;
    }
    if (await refreshInFlight.promise) {
      if (ownerChanged()) return sessionChanged;
      result = await baseQuery(args, api, extraOptions);
    }
    return ownerChanged() ? sessionChanged : result;
  };
}
