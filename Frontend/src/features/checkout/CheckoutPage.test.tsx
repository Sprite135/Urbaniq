import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import CheckoutPage from './CheckoutPage';

const mocks = vi.hoisted(() => ({ cartError: false, addressesError: false, retryCart: vi.fn(), retryAddresses: vi.fn() }));
vi.mock('react-redux', () => ({ useDispatch: () => vi.fn() }));
vi.mock('@/features/cart/cartApiSlice', () => ({ useGetCartQuery: () => ({ isError: mocks.cartError, isLoading: false, refetch: mocks.retryCart }) }));
vi.mock('./addressApiSlice', () => ({ useGetAddressesQuery: () => ({ data: [], isError: mocks.addressesError, isLoading: false, refetch: mocks.retryAddresses }), useDeleteAddressMutation: () => [vi.fn()] }));
vi.mock('@/features/orders/orderApiSlice', () => ({ useLazyValidateDeliveryQuery: () => [vi.fn(), { isFetching: false }] }));
vi.mock('./components/AddressForm', () => ({ default: () => null }));
vi.mock('./components/OrderSummary', () => ({ default: () => null }));
vi.mock('./components/PaymentForm', () => ({ default: () => null }));
vi.mock('./components/OrderSuccessScreen', () => ({ default: () => null }));
vi.mock('./useCheckoutCoupon', () => ({ useCheckoutCoupon: (_code: string, cart: unknown) => ({ cart, pending: false }) }));

afterEach(() => { cleanup(); mocks.cartError = false; mocks.addressesError = false; });

describe('checkout connection failures', () => {
  it.each(['cartError', 'addressesError'] as const)('shows a retry instead of redirecting or pretending the cart is empty: %s', key => {
    mocks[key] = true;
    render(<MemoryRouter><CheckoutPage /></MemoryRouter>);
    expect(screen.getByRole('alert')).toHaveTextContent('No pudimos cargar tu compra');
    expect(screen.getByRole('link', { name: 'Volver al carrito' })).toHaveAttribute('href', '/cart');
    fireEvent.click(screen.getByRole('button', { name: 'Volver a intentar' }));
    expect(mocks.retryCart).toHaveBeenCalledOnce();
    expect(mocks.retryAddresses).toHaveBeenCalledOnce();
  });
});
