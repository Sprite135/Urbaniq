import type { LocalCartItem } from './cartSlice';

export async function transferGuestCart(
  items: LocalCartItem[],
  add: (item: { productId: string; productVariantId: string; quantity: number; deliveryCode?: string }) => Promise<unknown>,
  removeTransferred: (key: string) => void,
): Promise<number> {
  let failed = 0;
  for (const item of items) {
    try {
      await add({ productId: item.id, productVariantId: item.productVariantId, quantity: item.cartQuantity, deliveryCode: item.deliveryCode });
      removeTransferred(item.cartItemKey);
    } catch {
      // Keep failed lines locally; a rejected item must not erase the remaining cart.
      failed++;
    }
  }
  return failed;
}
