import { afterEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, renderHook } from '@testing-library/react';
import { useWishlistProduct } from './useWishlistProduct';

const mocks = vi.hoisted(() => ({ navigate: vi.fn(), token: null as string | null, add: vi.fn() }));
vi.mock('react-router-dom', () => ({ useNavigate: () => mocks.navigate, useLocation: () => ({ pathname: '/catalog', search: '?search=laptop' }) }));
vi.mock('react-redux', () => ({ useSelector: () => mocks.token }));
vi.mock('./wishlistApiSlice', () => ({ useGetWishlistQuery: () => ({}), useAddToWishlistMutation: () => [mocks.add, { isLoading: false }], useRemoveWishlistItemMutation: () => [vi.fn(), { isLoading: false }] }));
afterEach(() => { cleanup(); vi.resetAllMocks(); mocks.token = null; });

describe('wishlist access', () => {
  it('opens the login page and preserves the catalog filters for a guest', async () => {
    const { result } = renderHook(() => useWishlistProduct('product'));
    await act(() => result.current.toggleWishlist());
    expect(mocks.navigate).toHaveBeenCalledWith('/login?redirectTo=%2Fcatalog%3Fsearch%3Dlaptop');
    expect(mocks.add).not.toHaveBeenCalled();
  });
});
