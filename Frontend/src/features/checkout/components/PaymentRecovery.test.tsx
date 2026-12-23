import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { CheckoutForm } from './PaymentForm';

const mocks = vi.hoisted(() => ({ place: vi.fn(), pay: vi.fn(), reserved: vi.fn(), success: vi.fn(), sandboxToken: vi.fn() }));
vi.mock('@stripe/stripe-js', () => ({ loadStripe: vi.fn() }));
vi.mock('@stripe/react-stripe-js', () => ({ useStripe: () => null, useElements: () => null, Elements: () => null, CardNumberElement: () => null, CardExpiryElement: () => null, CardCvcElement: () => null }));
vi.mock('./MercadoPagoCardForm', () => ({
  default: ({ onSubmit }: { onSubmit: (card: { token: string; payment_method_id: string; paymentType: string; installments: number; payer: { email: string } }) => Promise<void> }) => (
    <button type="button" onClick={() => {
      void onSubmit({ token: 'sandbox-token', payment_method_id: 'visa', paymentType: 'credit_card', installments: 1, payer: { email: 'buyer@example.com' } }).catch(() => undefined);
    }}>Pagar con tarjeta</button>
  ),
}));
vi.mock('../paymentApiSlice', () => ({
  useCreateMercadoPagoCardPaymentMutation: () => [mocks.pay], useCreatePaymentIntentMutation: () => [vi.fn()], useCreateYapeSandboxPaymentMutation: () => [vi.fn()],
  useCreateSandboxCardTokenMutation: () => [mocks.sandboxToken],
  useGetMerchantMethodsQuery: () => ({}), useGetPaymentConfigQuery: () => ({}), useGetShippingConfigQuery: () => ({}), useVerifyPaymentMutation: () => [vi.fn()],
}));
vi.mock('@/features/orders/orderApiSlice', () => ({ usePlaceOrderMutation: () => [mocks.place], useAttachVoucherMutation: () => [vi.fn()] }));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

function renderCheckout(payImmediately = true) {
  mocks.place.mockReturnValue({ unwrap: () => Promise.resolve({ orderId: 'saved-order' }) });
  render(<MemoryRouter><CheckoutForm cart={{ cartId: 'cart', items: [], totalPrice: 100, finalAmount: 100, totalCount: 0, totalDiscount: 0 }} addressId="address" onBack={vi.fn()} onOrderSuccess={mocks.success} onOrderReserved={mocks.reserved} stripeEnabled={false} mercadoPagoEnabled mercadoPagoSandboxMode mercadoPagoPublicKey="TEST-public" shippingConfig={{ limaMetropolitanaFee: 10, provinceFee: 25, freeShippingThreshold: 0 }} /></MemoryRouter>);
  if (payImmediately) fireEvent.click(screen.getByRole('button', { name: 'Pagar con tarjeta' }));
}

describe('payment recovery after order reservation', () => {
  it('links to the saved order when the gateway fails, without offering a duplicate checkout', async () => {
    mocks.pay.mockReturnValue({ unwrap: () => Promise.reject(new Error('Gateway unavailable')) });
    renderCheckout();
    expect(await screen.findByRole('link', { name: 'Continuar con mi pedido' })).toHaveAttribute('href', '/orders/saved-order');
    expect(mocks.reserved).toHaveBeenCalledWith('saved-order');
    expect(mocks.place).toHaveBeenCalledOnce();
    expect(screen.queryByRole('button', { name: 'Reintentar' })).not.toBeInTheDocument();
  });

  it('keeps a pending payment available for verification without reporting success', async () => {
    mocks.pay.mockReturnValue({ unwrap: () => Promise.resolve({ paymentId: '1234', status: 'in_process', isPaid: false }) });
    renderCheckout();
    expect(await screen.findByRole('link', { name: 'Ver mi pedido' })).toHaveAttribute('href', '/orders/saved-order?payment_id=1234');
    expect(mocks.place).toHaveBeenCalledWith(expect.objectContaining({ paymentMethod: 'mercadopago-card' }));
    expect(mocks.pay).toHaveBeenCalledWith(expect.objectContaining({ orderId: 'saved-order', token: 'sandbox-token' }));
    expect(mocks.success).not.toHaveBeenCalled();
  });

  it('completes the checkout inline after the server confirms the charge', async () => {
    mocks.pay.mockReturnValue({ unwrap: () => Promise.resolve({ paymentId: '1234', status: 'approved', isPaid: true, totalPrice: 110 }) });
    renderCheckout();
    await waitFor(() => expect(mocks.success).toHaveBeenCalledWith(expect.objectContaining({
      orderId: 'saved-order', paymentMethod: 'mercadopago-card', totalAmount: 110,
    })));
  });

  it('fills the test card before reserving an order or requesting a payment token', async () => {
    mocks.sandboxToken.mockReturnValue({ unwrap: () => Promise.resolve({ token: 'preset-token' }) });
    mocks.pay.mockReturnValue({ unwrap: () => Promise.resolve({ status: 'approved', isPaid: true, totalPrice: 110 }) });
    renderCheckout(false);
    fireEvent.click(screen.getByRole('button', { name: 'Llenar datos de prueba' }));
    expect(screen.getByLabelText('Titular')).toHaveValue('APRO');
    expect(mocks.sandboxToken).not.toHaveBeenCalled();
    expect(mocks.place).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole('button', { name: 'Pagar de prueba' }));
    await waitFor(() => expect(mocks.pay).toHaveBeenCalledWith(expect.objectContaining({
      token: 'preset-token', paymentMethodId: 'master', installments: 1,
    })));
    expect(mocks.place).toHaveBeenCalledOnce();
  });
});
