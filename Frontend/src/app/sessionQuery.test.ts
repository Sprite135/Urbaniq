import { describe, expect, it, vi } from 'vitest';
import type { BaseQueryApi, BaseQueryFn, FetchArgs, FetchBaseQueryError } from '@reduxjs/toolkit/query';
import authReducer, { logout, setCredentials } from '@/features/auth/authSlice';
import { createSessionQuery } from './sessionQuery';

type Query = BaseQueryFn<string | FetchArgs, unknown, FetchBaseQueryError>;
const credentials = (id = 'a', token = 'old') => ({ user: { userId: id, name: 'Test', email: 'test@example.invalid', role: 'User' }, accessToken: token, refreshToken: '' });
function harness() {
  let auth = authReducer(undefined, setCredentials(credentials()));
  const dispatch = vi.fn((action: Parameters<typeof authReducer>[1]) => { auth = authReducer(auth, action); return action; });
  return { api: { getState: () => ({ auth }), dispatch } as unknown as BaseQueryApi, dispatch, auth: () => auth };
}

describe('session renewal and delayed requests', () => {
  it('renews protected account requests and retries with the new credentials', async () => {
    const { api, auth } = harness();
    const base = vi.fn<Query>().mockResolvedValueOnce({ error: { status: 401, data: {} } }).mockResolvedValueOnce({ data: credentials('a', 'renewed') }).mockResolvedValueOnce({ data: { profile: 'a' } });
    expect(await createSessionQuery(base)('/Auth/me', api, {})).toEqual({ data: { profile: 'a' } });
    expect(auth().token).toBe('renewed');
    expect(base.mock.calls[1][0]).toMatchObject({ url: '/Auth/refresh-token' });
  });

  it.each(['FETCH_ERROR', 503] as const)('preserves the session when renewal temporarily fails: %s', async status => {
    const { api, auth } = harness();
    const base = vi.fn<Query>().mockResolvedValueOnce({ error: { status: 401, data: {} } }).mockResolvedValueOnce(status === 'FETCH_ERROR' ? { error: { status, error: 'Offline' } } : { error: { status, data: {} } });
    await createSessionQuery(base)('/Order/user-orders', api, {});
    expect(auth().isAuthenticated).toBe(true);
  });

  it('logs out when the refresh session is rejected', async () => {
    const { api, auth } = harness();
    const base = vi.fn<Query>().mockResolvedValue({ error: { status: 401, data: {} } });
    await createSessionQuery(base)('/Auth/me', api, {});
    expect(auth().isAuthenticated).toBe(false);
  });

  it('shares one renewal among concurrent expired requests', async () => {
    const { api, auth } = harness();
    let finish!: (result: { data: ReturnType<typeof credentials> }) => void;
    const refresh = new Promise<{ data: ReturnType<typeof credentials> }>(resolve => { finish = resolve; });
    let refreshCount = 0;
    const base = vi.fn<Query>(async args => {
      if (typeof args !== 'string') { refreshCount++; return refresh; }
      return auth().token === 'old' ? { error: { status: 401, data: {} } } : { data: args };
    });
    const query = createSessionQuery(base);
    const first = query('/Cart', api, {});
    const second = query('/Auth/me', api, {});
    await Promise.resolve();
    finish({ data: credentials('a', 'renewed') });
    const results = await Promise.all([first, second]);
    expect(refreshCount).toBe(1);
    expect(results.every(result => 'data' in result)).toBe(true);
  });

  it('discards a late private response after switching accounts', async () => {
    const { api, dispatch } = harness();
    let finish!: (result: { data: string }) => void;
    const base = vi.fn<Query>(() => new Promise(resolve => { finish = resolve; }));
    const result = createSessionQuery(base)('/Order/user-orders', api, {});
    dispatch(setCredentials(credentials('b', 'other')));
    finish({ data: 'private orders of a' });
    expect(await result).toHaveProperty('error.status', 'CUSTOM_ERROR');
    expect(base).toHaveBeenCalledOnce();
  });

  it('does not restore a session after logout while renewal is pending', async () => {
    const { api, dispatch, auth } = harness();
    let finish!: (result: { data: ReturnType<typeof credentials> }) => void;
    const base = vi.fn<Query>().mockResolvedValueOnce({ error: { status: 401, data: {} } }).mockImplementationOnce(() => new Promise(resolve => { finish = resolve; }));
    const result = createSessionQuery(base)('/Cart', api, {});
    await Promise.resolve();
    dispatch(logout());
    finish({ data: credentials('a', 'renewed') });
    await result;
    expect(auth().isAuthenticated).toBe(false);
    expect(base).toHaveBeenCalledTimes(2);
  });
});
