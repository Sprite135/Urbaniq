import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, renderHook, waitFor } from '@testing-library/react';
import { useCheckoutCoupon } from './useCheckoutCoupon';
import type { CartResponse } from '@/features/cart/cartApiSlice';

const mocks = vi.hoisted(() => ({ validate: vi.fn() }));
vi.mock('@/features/orders/orderApiSlice', () => ({ useValidateCouponMutation: () => [mocks.validate] }));
const cart = { cartId: 'cart', items: [{ productId: 'product', quantity: 1, price: 100 }], finalAmount: 100, totalPrice: 100, totalDiscount: 0, totalCount: 1 } as CartResponse;
afterEach(() => { cleanup(); mocks.validate.mockReset(); });

describe('checkout coupon verification', () => {
  it('uses the verified discount and passes the code to the payment cart', async () => {
    mocks.validate.mockReturnValue({ unwrap: () => Promise.resolve({ isValid: true, discountAmount: 10 }) });
    const { result, rerender } = renderHook(({ total }) => useCheckoutCoupon('TEST10', { ...cart, finalAmount: total }), { initialProps: { total: 100 } });
    expect(result.current.pending).toBe(true);
    await waitFor(() => expect(result.current.cart?.finalAmount).toBe(90));
    expect(result.current.cart?.couponCode).toBe('TEST10');
    expect(result.current.cart?.couponDiscount).toBe(10);
    mocks.validate.mockReturnValue({ unwrap: () => new Promise(() => {}) });
    rerender({ total: 200 });
    expect(result.current.pending).toBe(true);
    expect(result.current.cart?.couponDiscount).toBeUndefined();
  });
  it('blocks an invalid coupon instead of silently proceeding at full price', async () => {
    mocks.validate.mockReturnValue({ unwrap: () => Promise.resolve({ isValid: false, errorMessage: 'Cupón expirado' }) });
    const { result } = renderHook(() => useCheckoutCoupon('OLD', cart));
    await waitFor(() => expect(result.current.error).toBe('Cupón expirado'));
  });
  it('ignores an older response after the coupon changes', async () => {
    let finishOld!: (value: unknown) => void;
    mocks.validate.mockReturnValueOnce({ unwrap: () => new Promise(resolve => { finishOld = resolve; }) }).mockReturnValue({ unwrap: () => Promise.resolve({ isValid: true, discountAmount: 20 }) });
    const { result, rerender } = renderHook(({ code }) => useCheckoutCoupon(code, cart), { initialProps: { code: 'OLD' } });
    rerender({ code: 'NEW' });
    await waitFor(() => expect(result.current.cart?.finalAmount).toBe(80));
    finishOld({ isValid: true, discountAmount: 90 });
    await waitFor(() => expect(result.current.cart?.couponCode).toBe('NEW'));
    expect(result.current.cart?.finalAmount).toBe(80);
  });
});
