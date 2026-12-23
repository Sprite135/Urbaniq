import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, fireEvent, waitFor, cleanup } from '@testing-library/react';
import AutomaticCouponRules from './AutomaticCouponRules';
const mocks = vi.hoisted(() => ({ save: vi.fn(), remove: vi.fn() }));
vi.mock('@/app/apiSlice', () => ({ apiSlice: { injectEndpoints: () => ({
  useAutomaticRulesQuery: () => ({ data: { items: [] }, isLoading: false, isError: false, refetch: vi.fn() }),
  useSaveAutomaticRuleMutation: () => [mocks.save, { isLoading: false }],
  useDeleteAutomaticRuleMutation: () => [mocks.remove, { isLoading: false }],
}) } }));
vi.mock('react-toastify', () => ({ toast: { success: vi.fn(), error: vi.fn() } }));
afterEach(() => { cleanup(); vi.clearAllMocks(); });
describe('automatic coupon rule administration', () => {
  it('creates a first-purchase rule using the administrative form', async () => {
    mocks.save.mockReturnValue({ unwrap: () => Promise.resolve({}) });
    render(<AutomaticCouponRules />);
    fireEvent.click(screen.getByRole('button', { name: /Beneficios automáticos/ }));
    fireEvent.change(screen.getByLabelText('Nombre'), { target: { value: 'Bienvenida' } });
    fireEvent.change(screen.getByLabelText('Prefijo del código'), { target: { value: 'WELCOME' } });
    fireEvent.click(screen.getByRole('button', { name: 'Guardar regla' }));
    await waitFor(() => expect(mocks.save).toHaveBeenCalledWith(expect.objectContaining({ data: expect.objectContaining({ name: 'Bienvenida', couponPrefix: 'WELCOME', triggerType: 1, discountType: 1, discountValue: 10 }) })));
  });
  it('requires event dates and offers only verifiable conditions', () => {
    render(<AutomaticCouponRules />);
    fireEvent.click(screen.getByRole('button', { name: /Beneficios automáticos/ }));
    const condition = screen.getByLabelText('Condición');
    expect(condition.querySelectorAll('option')).toHaveLength(3);
    fireEvent.change(condition, { target: { value: '5' } });
    expect(screen.getByLabelText('Inicio del evento')).toBeRequired();
    expect(screen.getByLabelText('Fin del evento')).toBeRequired();
  });
});
