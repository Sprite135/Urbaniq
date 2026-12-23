import { describe, expect, it, vi } from 'vitest';
import { transferGuestCart } from './transferGuestCart';
import type { LocalCartItem } from './cartSlice';

const items = ['a', 'b'].map(id => ({ id, productVariantId: `variant-${id}`, cartQuantity: 2, cartItemKey: `${id}:variant-${id}` }) as LocalCartItem);

describe('guest cart transfer at login', () => {
  it('transfers the chosen variants and quantities and removes only confirmed lines', async () => {
    const add = vi.fn().mockResolvedValue(undefined);
    const remove = vi.fn();
    expect(await transferGuestCart(items, add, remove)).toBe(0);
    expect(add).toHaveBeenNthCalledWith(1, { productId: 'a', productVariantId: 'variant-a', quantity: 2, deliveryCode: undefined });
    expect(add).toHaveBeenCalledTimes(2);
    expect(remove.mock.calls).toEqual([['a:variant-a'], ['b:variant-b']]);
  });
  it('retains a rejected product without preventing other products from transferring', async () => {
    const add = vi.fn().mockRejectedValueOnce(new Error('No stock')).mockResolvedValueOnce(undefined);
    const remove = vi.fn();
    expect(await transferGuestCart(items, add, remove)).toBe(1);
    expect(remove.mock.calls).toEqual([['b:variant-b']]);
  });
});
