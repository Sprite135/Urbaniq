import { Link } from 'react-router-dom';

export default function AccountNotice() {
  return (
    <aside className="mb-5 rounded-lg border border-[#d7b46a] bg-[#f8f5ee] p-4 text-sm leading-6 text-[#111827]">
      <p className="font-bold">Urbaniq · Proyecto académico</p>
      <p>Esta cuenta pertenece únicamente a Urbaniq. Usa una contraseña exclusiva para este sitio; no introduzcas la contraseña de tu correo ni de otros servicios.</p>
      <Link to="/legal/privacy" className="font-semibold underline underline-offset-2">Consulta cómo se utilizan tus datos</Link>
    </aside>
  );
}
