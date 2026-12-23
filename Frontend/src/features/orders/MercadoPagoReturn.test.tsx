import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import MercadoPagoReturn from './MercadoPagoReturn';

const mocks = vi.hoisted(() => ({ verify: vi.fn(), result: { isLoading: false, isUninitialized: false, isError: false, data: { status: 'pending', isPaid: false } } }));
vi.mock('../checkout/paymentApiSlice', () => ({ useVerifyMercadoPagoPaymentMutation: () => [mocks.verify, mocks.result] }));
afterEach(cleanup);
beforeEach(() => { vi.clearAllMocks(); mocks.result.data = { status: 'pending', isPaid: false }; });
const show = (query: string) => render(<MemoryRouter initialEntries={['/orders/order-one' + query]}><MercadoPagoReturn orderId="order-one" /></MemoryRouter>);

describe('Mercado Pago return verification', () => {
  it('does not claim payment from a forged approved query parameter', () => {
    show('?payment=approved');
    expect(mocks.verify).not.toHaveBeenCalled();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });
  it('queries the server and keeps a provider-pending payment unconfirmed', () => {
    show('?payment_id=12345&status=approved');
    expect(mocks.verify).toHaveBeenCalledWith({ orderId: 'order-one', paymentId: '12345' });
    expect(screen.getByRole('status')).toHaveTextContent('todavía no está confirmado');
  });
  it('shows success only when the server confirms the order is paid', () => {
    mocks.result.data = { status: 'approved', isPaid: true };
    show('?collection_id=12345');
    expect(screen.getByRole('status')).toHaveTextContent('confirmó el pago');
  });
});
