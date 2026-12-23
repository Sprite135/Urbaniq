import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import ChangePasswordForm from './ChangePasswordForm';

const mocks = vi.hoisted(() => ({ change: vi.fn(), dispatch: vi.fn(), owner: 'customer' }));
vi.mock('react-redux', () => ({ useDispatch: () => mocks.dispatch, useStore: () => ({ getState: () => ({ auth: { user: { userId: mocks.owner } } }) }) }));
vi.mock('@/features/auth/authApiSlice', () => ({ useChangePasswordMutation: () => [(data: unknown) => ({ unwrap: () => mocks.change(data) }), { isLoading: false }] }));
vi.mock('react-toastify', () => ({ toast: { success: vi.fn() } }));
afterEach(() => { cleanup(); vi.clearAllMocks(); mocks.owner = 'customer'; });

function fill(confirmation = 'Exclusive456!') {
  render(<MemoryRouter initialEntries={['/profile']}><Routes><Route path="/profile" element={<ChangePasswordForm />} /><Route path="/login" element={<div>Volver a iniciar sesión</div>} /></Routes></MemoryRouter>);
  fireEvent.change(screen.getByLabelText('Contraseña actual de Urbaniq'), { target: { value: 'Original123!' } });
  fireEvent.change(screen.getByLabelText('Nueva contraseña'), { target: { value: 'Exclusive456!' } });
  fireEvent.change(screen.getByLabelText('Confirmar nueva contraseña'), { target: { value: confirmation } });
  fireEvent.click(screen.getByRole('button', { name: 'Actualizar contraseña' }));
}

describe('cambio de contraseña', () => {
  it('does not submit mismatched passwords', () => {
    fill('Other789!');
    expect(screen.getByRole('alert')).toHaveTextContent('no coinciden');
    expect(mocks.change).not.toHaveBeenCalled();
  });
  it('logs out and returns to login after success', async () => {
    mocks.change.mockResolvedValue({ message: 'OK' });
    fill();
    await screen.findByText('Volver a iniciar sesión');
    expect(mocks.dispatch).toHaveBeenCalledWith({ type: 'auth/logout' });
  });
  it('keeps the session when current password is rejected', async () => {
    mocks.change.mockRejectedValue({ data: { message: 'La contraseña actual no es correcta.' } });
    fill();
    expect(await screen.findByRole('alert')).toHaveTextContent('actual no es correcta');
    expect(mocks.dispatch).not.toHaveBeenCalled();
  });
  it('does not log out an account that changed during submission', async () => {
    let complete!: (value: unknown) => void;
    mocks.change.mockImplementation(() => new Promise(resolve => { complete = resolve; }));
    fill();
    mocks.owner = 'other-customer';
    complete({ message: 'OK' });
    await waitFor(() => expect(screen.getByLabelText('Nueva contraseña')).toHaveValue(''));
    expect(mocks.dispatch).not.toHaveBeenCalled();
  });
});
