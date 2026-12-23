import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import SupportChat from './SupportChat';

vi.mock('react-redux', () => ({ useSelector: () => false }));
vi.mock('@/features/checkout/paymentApiSlice', () => ({ useGetShippingConfigQuery: () => ({ data: { limaMetropolitanaFee: 10, provinceFee: 25, freeShippingThreshold: 0 } }) }));
afterEach(cleanup);

function openChat() {
  render(<MemoryRouter><SupportChat /></MemoryRouter>);
  fireEvent.click(screen.getByRole('button', { name: 'Abrir asistente de Urbaniq' }));
  return screen.getByRole('textbox', { name: 'Tu pregunta para Urbaniq' });
}

describe('interacción del chatbot', () => {
  it('opens, focuses, answers with shipping configuration and restores focus on Escape', () => {
    const input = openChat();
    expect(input).toHaveFocus();
    fireEvent.click(screen.getByRole('button', { name: 'Envíos y entregas' }));
    expect(screen.getByRole('log')).toHaveTextContent('10.00');
    expect(screen.getByRole('log')).toHaveTextContent('25.00');
    fireEvent.keyDown(input, { key: 'Escape' });
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Abrir asistente de Urbaniq' })).toHaveFocus();
  });

  it('rejects empty questions, submits text, explains its limits and offers the correct WhatsApp', () => {
    const input = openChat();
    expect(screen.getByRole('button', { name: 'Enviar pregunta' })).toBeDisabled();
    fireEvent.change(input, { target: { value: '¿Eres IA real?' } });
    fireEvent.submit(input.closest('form')!);
    expect(screen.getByRole('log')).toHaveTextContent('sin IA generativa');
    expect(input).toHaveValue('');
    expect(screen.getByRole('link', { name: /Hablar con atención al cliente por WhatsApp/ })).toHaveAttribute('href', expect.stringContaining('https://wa.me/51939810000?text='));
  });

  it('navigates to the help link and closes the panel after a payment question', () => {
    openChat();
    fireEvent.click(screen.getByRole('button', { name: 'Métodos de pago' }));
    expect(screen.getByRole('log')).toHaveTextContent('no transfieras de nuevo');
    const link = screen.getByRole('link', { name: /Ver ayuda de pagos/ });
    expect(link).toHaveAttribute('href', '/help#payments');
    fireEvent.click(link);
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });
});
