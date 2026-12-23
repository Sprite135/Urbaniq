import { afterEach, describe, expect, it } from 'vitest';
import { cleanup, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';
import { renderWithProviders } from '@/test/test-utils';
import OrderSuccessScreen from './OrderSuccessScreen';

describe('confirmación de transferencia', () => {
  afterEach(cleanup);
  it('mantiene el pago pendiente y abre el tracker del pedido recién creado', async () => {
    renderWithProviders(
      <Routes>
        <Route path="/" element={<OrderSuccessScreen orderId="new-order" paymentMethod="yape" cart={{ cartId: 'cart-1', items: [], totalPrice: 100, totalDiscount: 0, totalCount: 0, finalAmount: 100 }} />} />
        <Route path="/orders/new-order" element={<div>Seguimiento del pedido creado</div>} />
      </Routes>,
    );
    expect(screen.getByText(/el pago está pendiente/)).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Pago pendiente de validación');
    expect(screen.queryByText('¡Pago exitoso!')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Ver mis pedidos ahora' }));
    expect(screen.getByText('Seguimiento del pedido creado')).toBeInTheDocument();
  });
  it('shows the checkout total including shipping instead of the product subtotal', () => {
    renderWithProviders(<OrderSuccessScreen orderId="test-order" paymentMethod="cod" totalAmount={125} cart={{ cartId: 'cart-1', items: [], totalPrice: 100, totalDiscount: 0, totalCount: 0, finalAmount: 100 }} />);
    expect(screen.getByText('S/ 125.00')).toBeInTheDocument();
    expect(screen.queryByText('S/ 100.00')).not.toBeInTheDocument();
    expect(screen.queryByText(/con QR/)).not.toBeInTheDocument();
  });
});
