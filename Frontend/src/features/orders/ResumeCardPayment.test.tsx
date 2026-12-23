import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import ResumeCardPayment from './ResumeCardPayment';

const mocks = vi.hoisted(() => ({ create: vi.fn(), verify: vi.fn(), confirm: vi.fn(), success: vi.fn(), error: vi.fn(), stripe: {} }));
vi.mock('react-toastify', () => ({ toast: { success: mocks.success, error: mocks.error } }));
vi.mock('@stripe/stripe-js', () => ({ loadStripe: () => mocks.stripe }));
vi.mock('@stripe/react-stripe-js', () => ({
  Elements: ({ children }: { children: React.ReactNode }) => children,
  useStripe: () => ({ confirmCardPayment: mocks.confirm }), useElements: () => ({ getElement: () => ({}) }),
  CardNumberElement: () => null, CardExpiryElement: () => null, CardCvcElement: () => null,
}));
vi.mock('@/features/checkout/paymentApiSlice', () => ({ useGetPaymentConfigQuery: () => ({ data: { publishableKey: 'pk_test_mock' } }), useCreatePaymentIntentMutation: () => [mocks.create], useVerifyPaymentMutation: () => [mocks.verify] }));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

describe('resuming card payment', () => {
  it.each([false, true])('only confirms payment when the server verifies success: %s', async successful => {
    mocks.create.mockReturnValue({ unwrap: () => Promise.resolve({ data: { clientSecret: 'test-secret' } }) });
    mocks.confirm.mockResolvedValue({ paymentIntent: { id: 'test-intent' } });
    mocks.verify.mockReturnValue({ unwrap: () => Promise.resolve({ data: { isSuccessful: successful } }) });
    render(<ResumeCardPayment orderId="test-order" />);
    fireEvent.click(screen.getByRole('button', { name: 'Pagar pedido' }));
    await waitFor(() => expect(successful ? mocks.success : mocks.error).toHaveBeenCalledOnce());
    expect(successful ? mocks.error : mocks.success).not.toHaveBeenCalled();
  });
});
