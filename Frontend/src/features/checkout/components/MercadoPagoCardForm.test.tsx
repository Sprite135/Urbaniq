import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import MercadoPagoCardForm from './MercadoPagoCardForm';

const create = vi.hoisted(() => vi.fn());
vi.mock('../mercadoPagoYape', () => ({
  loadMercadoPago: async () => ({ bricks: () => ({ create }) }),
}));

afterEach(() => {
  cleanup();
  vi.useRealTimers();
  create.mockReset();
});

it('offers a retry if Mercado Pago never finishes creating the form', async () => {
  vi.useFakeTimers();
  create.mockImplementationOnce(() => new Promise(() => {}));
  create.mockImplementationOnce(async (_type, _target, { callbacks }) => {
    callbacks.onReady();
    return { unmount: vi.fn() };
  });

  render(<MercadoPagoCardForm publicKey="TEST-key" amount={115} onSubmit={vi.fn()} />);
  expect(screen.getByRole('status')).toHaveTextContent('Cargando formulario');

  await act(async () => { await vi.advanceTimersByTimeAsync(20_000); });
  expect(screen.getByRole('alert')).toHaveTextContent('No se pudo cargar');

  await act(async () => { fireEvent.click(screen.getByRole('button', { name: 'Volver a cargar' })); });
  expect(create).toHaveBeenCalledTimes(2);
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  expect(screen.queryByRole('status')).not.toBeInTheDocument();
});
