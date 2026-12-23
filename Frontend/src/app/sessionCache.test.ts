import { describe, expect, it } from 'vitest';
import { store } from './store';
import { apiSlice } from './apiSlice';
import { logout, setCredentials } from '@/features/auth/authSlice';

const testApi = apiSlice.injectEndpoints({ endpoints: builder => ({
  sessionCacheProbe: builder.query<{ privateData: string }, void>({ queryFn: () => ({ data: { privateData: 'not requested' } }) }),
}) });
const signIn = (userId: string) => setCredentials({ user: { userId, name: 'Prueba', email: 'test@example.invalid', role: 'User' }, accessToken: `test-${userId}`, refreshToken: '' });
const cached = () => testApi.endpoints.sessionCacheProbe.select()(store.getState()).data;

describe('private API cache across sessions', () => {
  it('clears cached account data on logout and account switches, retaining it on token refresh', async () => {
    store.dispatch(signIn('customer-a'));
    await store.dispatch(testApi.util.upsertQueryData('sessionCacheProbe', undefined, { privateData: 'customer-a' }));
    expect(cached()?.privateData).toBe('customer-a');
    store.dispatch(signIn('customer-a'));
    expect(cached()?.privateData).toBe('customer-a');
    store.dispatch(logout());
    expect(cached()).toBeUndefined();
    store.dispatch(signIn('customer-a'));
    await store.dispatch(testApi.util.upsertQueryData('sessionCacheProbe', undefined, { privateData: 'customer-a' }));
    store.dispatch(signIn('customer-b'));
    expect(cached()).toBeUndefined();
    store.dispatch(logout());
  });
});
