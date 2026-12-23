import { describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import OrderSummary from './OrderSummary';
import type { Address } from '../addressApiSlice';
import type { CartResponse } from '@/features/cart/cartApiSlice';

const mocks = vi.hoisted(() => ({ shipping: undefined as undefined | { limaMetropolitanaFee: number; provinceFee: number; freeShippingThreshold: number } }));
vi.mock('../paymentApiSlice', () => ({ useGetShippingConfigQuery: () => ({ data: mocks.shipping }) }));
vi.mock('@/features/cart/cartApiSlice', () => ({
  useRemoveFromCartMutation: () => [vi.fn()],
  useIncreaseQuantityMutation: () => [vi.fn(), { isLoading: false }],
  useDecreaseQuantityMutation: () => [vi.fn(), { isLoading: false }],
}));
const cart: CartResponse = { cartId: 'cart', items: [], totalPrice: 200, totalDiscount: 0, totalCount: 0, finalAmount: 200 };
const address: Address = { addressId: 'address', fullName: 'María Muñoz', phoneNumber: '900000002', deliveryZone: 'LimaMetropolitana', houseName: 'Prueba 123', place: 'Lima', reference: 'Prueba', landMark: 'Prueba' };

describe('importe de envío en el resumen', () => {
  it.each([['LimaMetropolitana', '210.00'], ['Provincias', '225.00']] as const)('incluye la tarifa de %s en el total', (zone, total) => {
    mocks.shipping = { limaMetropolitanaFee: 10, provinceFee: 25, freeShippingThreshold: 0 };
    const { unmount } = render(<OrderSummary cart={cart} address={{ ...address, deliveryZone: zone }} onBack={vi.fn()} onContinue={vi.fn()} />);
    expect(screen.getByText(`S/ ${total}`)).toBeInTheDocument();
    expect(screen.queryByText('GRATIS')).not.toBeInTheDocument();
    unmount();
  });
  it('no anuncia envío gratuito cuando todavía no hay configuración', () => {
    cleanup();
    mocks.shipping = undefined;
    render(<OrderSummary cart={cart} address={address} onBack={vi.fn()} onContinue={vi.fn()} />);
    expect(screen.getByText('Pendiente de confirmar')).toBeInTheDocument();
    expect(screen.getByText('Productos (sin envío)')).toBeInTheDocument();
    expect(screen.queryByText('GRATIS')).not.toBeInTheDocument();
  });
});
