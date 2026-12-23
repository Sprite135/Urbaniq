import { useEffect, useState } from 'react';
import { useValidateCouponMutation } from '@/features/orders/orderApiSlice';
import type { CartResponse } from '@/features/cart/cartApiSlice';
import { getApiErrorMessage } from '@/app/apiError';

export function useCheckoutCoupon(code: string, cart?: CartResponse) {
  const [validate] = useValidateCouponMutation();
  const [result, setResult] = useState<{ key: string; discount?: number; error?: string }>();
  const request = cart ? JSON.stringify({ code, cartTotal: cart.finalAmount, productIds: cart.items.map(item => item.productId), categoryIds: [] }) : '';
  // Include quantities and prices so a changed cart cannot reuse a stale discount.
  const key = JSON.stringify([request, cart?.items]);

  useEffect(() => {
    if (!code || !cart?.items.length) return;
    let active = true;
    validate(JSON.parse(request)).unwrap().then(response => {
      if (!active) return;
      const valid = response.isValid && Number.isFinite(response.discountAmount) && response.discountAmount >= 0 && response.discountAmount <= cart.finalAmount;
      setResult(valid ? { key, discount: response.discountAmount } : { key, error: response.errorMessage || 'El cupón no es válido para esta compra.' });
    }).catch(error => {
      if (active) setResult({ key, error: getApiErrorMessage(error, 'No pudimos comprobar el cupón. Vuelve al carrito para reintentarlo o continúa sin cupón.') });
    });
    return () => { active = false; };
  }, [code, request, key, validate, cart?.finalAmount, cart?.items.length]);

  if (!code) return { cart, pending: false };
  if (!result || result.key !== key) return { cart, pending: true };
  if (result.error) return { cart, pending: false, error: result.error };
  const discount = result.discount ?? 0;
  return { cart: cart ? { ...cart, couponCode: code, couponDiscount: discount, finalAmount: cart.finalAmount - discount } : cart, pending: false };
}
