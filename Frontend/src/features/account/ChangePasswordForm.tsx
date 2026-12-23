import { useState, type FormEvent } from 'react';
import { useDispatch, useStore } from 'react-redux';
import { useNavigate } from 'react-router-dom';
import { toast } from 'react-toastify';
import type { RootState } from '@/app/store';
import { useChangePasswordMutation } from '@/features/auth/authApiSlice';
import { logout } from '@/features/auth/authSlice';
import { getApiErrorMessage } from '@/app/apiError';

export default function ChangePasswordForm() {
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [error, setError] = useState('');
  const [changePassword, { isLoading }] = useChangePasswordMutation();
  const dispatch = useDispatch();
  const store = useStore<RootState>();
  const navigate = useNavigate();

  async function submit(event: FormEvent) {
    event.preventDefault();
    setError('');
    if (newPassword !== confirmation) return setError('Las contraseñas no coinciden.');
    if (newPassword === currentPassword) return setError('Elige una contraseña diferente de la actual.');
    if (newPassword.length < 8 || newPassword.length > 20 || !/[A-Z]/.test(newPassword) || !/[a-z]/.test(newPassword) || !/[0-9]/.test(newPassword) || !/[^a-zA-Z0-9]/.test(newPassword))
      return setError('Usa de 8 a 20 caracteres con mayúscula, minúscula, número y símbolo.');
    const owner = store.getState().auth.user?.userId;
    try {
      await changePassword({ currentPassword, newPassword }).unwrap();
      setCurrentPassword(''); setNewPassword(''); setConfirmation('');
      if (store.getState().auth.user?.userId !== owner) return;
      dispatch(logout());
      toast.success('Contraseña actualizada. Vuelve a iniciar sesión con tu nueva contraseña.');
      navigate('/login', { replace: true });
    } catch (failure) {
      setError(getApiErrorMessage(failure, 'No se pudo cambiar la contraseña. Comprueba los datos e inténtalo nuevamente.'));
    }
  }

  const fieldClass = 'mt-2 w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 focus:outline-2 focus:outline-[#9d731e] dark:border-[#3a3d45] dark:bg-[#0e0f12] dark:text-[#ece7dd]';
  return <section aria-labelledby="password-heading" className="mt-6 border border-gray-100 bg-white p-6 dark:border-[#26282e] dark:bg-[#16181d]">
    <h2 id="password-heading" className="text-xl font-bold text-gray-900 dark:text-[#ece7dd]">Cambiar contraseña</h2>
    <p id="password-guidance" className="mt-2 text-sm text-gray-600 dark:text-[#9ca3af]">Usa una contraseña exclusiva para Urbaniq, diferente de la de Google y otros servicios. Al cambiarla, se cerrarán tus sesiones de Urbaniq. No necesitas un código por correo.</p>
    <form onSubmit={submit} className="mt-5 space-y-4">
      <div><label htmlFor="current-password" className="text-sm font-medium text-gray-700 dark:text-[#d8d2c8]">Contraseña actual de Urbaniq</label>
        <input id="current-password" name="currentPassword" type="password" autoComplete="current-password" required maxLength={128} value={currentPassword} onChange={e => setCurrentPassword(e.target.value)} className={fieldClass} /></div>
      <div><label htmlFor="new-password" className="text-sm font-medium text-gray-700 dark:text-[#d8d2c8]">Nueva contraseña</label>
        <input id="new-password" name="newPassword" type="password" autoComplete="new-password" required minLength={8} maxLength={20} aria-describedby="password-guidance password-rules" value={newPassword} onChange={e => setNewPassword(e.target.value)} className={fieldClass} />
        <p id="password-rules" className="mt-2 text-xs text-gray-600 dark:text-[#9ca3af]">De 8 a 20 caracteres con mayúscula, minúscula, número y símbolo.</p></div>
      <div><label htmlFor="confirm-new-password" className="text-sm font-medium text-gray-700 dark:text-[#d8d2c8]">Confirmar nueva contraseña</label>
        <input id="confirm-new-password" name="confirmNewPassword" type="password" autoComplete="new-password" required minLength={8} maxLength={20} value={confirmation} onChange={e => setConfirmation(e.target.value)} className={fieldClass} /></div>
      {error && <p role="alert" className="text-sm font-medium text-red-600 dark:text-red-400">{error}</p>}
      <button type="submit" disabled={isLoading} className="min-h-12 rounded-lg bg-[#17191e] px-6 py-3 text-sm font-bold text-[#e2c77f] disabled:opacity-50">{isLoading ? 'Actualizando…' : 'Actualizar contraseña'}</button>
    </form>
  </section>;
}
