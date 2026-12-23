import { useState } from 'react';
import { apiSlice } from '@/app/apiSlice';
import { getApiErrorMessage } from '@/app/apiError';
import { toast } from 'react-toastify';

type RuleInput = { name: string; description: string; triggerType: number; couponPrefix: string; discountType: number; discountValue: number; validityDays: number; minimumPurchaseAmount?: number; eventStartDate?: string; eventEndDate?: string };
type Rule = RuleInput & { ruleId: number; generatedCouponsCount: number };
const rulesApi = apiSlice.injectEndpoints({ endpoints: builder => ({
  automaticRules: builder.query<{ items: Rule[] }, void>({ query: () => '/AutoCouponRule?pageSize=100', providesTags: ['Coupon'] }),
  saveAutomaticRule: builder.mutation<Rule, { id?: number; data: RuleInput }>({ query: ({ id, data }) => ({ url: `/AutoCouponRule${id ? `/${id}` : ''}`, method: id ? 'PUT' : 'POST', body: data }), invalidatesTags: ['Coupon'] }),
  deleteAutomaticRule: builder.mutation<void, number>({ query: id => ({ url: `/AutoCouponRule/${id}`, method: 'DELETE' }), invalidatesTags: ['Coupon'] }),
}) });
const blank = { name: '', description: '', triggerType: 1, couponPrefix: '', discountType: 1, discountValue: 10, validityDays: 30, minimumPurchaseAmount: 100, eventStartDate: '', eventEndDate: '' };

export default function AutomaticCouponRules() {
  const { data, isLoading, isError, refetch } = rulesApi.useAutomaticRulesQuery();
  const [save, { isLoading: saving }] = rulesApi.useSaveAutomaticRuleMutation();
  const [remove, { isLoading: removing }] = rulesApi.useDeleteAutomaticRuleMutation();
  const [form, setForm] = useState(blank); const [editing, setEditing] = useState<number>();
  const [confirmId, setConfirmId] = useState<number>();
  const [open, setOpen] = useState(false);
  return <section className="mb-6 rounded-xl border border-[#d8cdbb] bg-white p-5 dark:border-gray-700 dark:bg-gray-900">
    <button type="button" className="flex w-full justify-between text-left font-bold" onClick={() => setOpen(!open)} aria-expanded={open}>Beneficios automáticos <span>{open ? '−' : '+'}</span></button>
    <p className="mt-2 text-sm text-gray-500">Un beneficio por regla y cuenta. El cliente puede solicitarlo desde sus cupones; el servidor verifica las condiciones.</p>
    {open && <div className="mt-4 space-y-4">
      {isLoading ? <p>Cargando reglas…</p> : isError ? <p role="alert">No se pudieron consultar las reglas. <button type="button" className="underline" onClick={() => void refetch()}>Reintentar</button></p> :
        <ul className="divide-y dark:divide-gray-700">{data?.items.map(rule => <li key={rule.ruleId} className="flex flex-wrap items-center justify-between gap-3 py-3">
          <span>{rule.name} · {rule.discountType === 1 ? `${rule.discountValue}%` : `S/ ${rule.discountValue}`} · {rule.generatedCouponsCount} generados</span>
          <div className="flex gap-3"><button type="button" className="underline" onClick={() => { setEditing(rule.ruleId); setForm({ ...blank, ...rule, minimumPurchaseAmount: rule.minimumPurchaseAmount || 100, eventStartDate: rule.eventStartDate?.slice(0, 16) || '', eventEndDate: rule.eventEndDate?.slice(0, 16) || '' }); }}>Editar</button>
          <button type="button" className="text-red-600 underline" onClick={() => setConfirmId(rule.ruleId)}>Desactivar regla</button></div>
        </li>)}</ul>}
      {confirmId !== undefined && <div role="alert" className="rounded border p-3 text-sm">La regla dejará de generar nuevos beneficios; los ya emitidos conservan su vigencia.
        <button type="button" disabled={removing} className="mx-3 underline" onClick={async () => { try { await remove(confirmId).unwrap(); setConfirmId(undefined); } catch (e) { toast.error(getApiErrorMessage(e, 'No se pudo desactivar')); } }}>Confirmar</button>
        <button type="button" onClick={() => setConfirmId(undefined)}>Cancelar</button>
      </div>}
      <form className="grid gap-3 sm:grid-cols-2" onSubmit={async e => {
        e.preventDefault();
        try { await save({ id: editing, data: { ...form,
          minimumPurchaseAmount: form.triggerType === 6 ? form.minimumPurchaseAmount : undefined,
          eventStartDate: form.triggerType === 5 ? new Date(form.eventStartDate).toISOString() : undefined,
          eventEndDate: form.triggerType === 5 ? new Date(form.eventEndDate).toISOString() : undefined,
        } }).unwrap(); toast.success('Regla guardada'); setForm(blank); setEditing(undefined); }
        catch (error) { toast.error(getApiErrorMessage(error, 'No se pudo guardar la regla')); }
      }}>
        <h3 className="font-bold sm:col-span-2">{editing ? 'Editar regla' : 'Nueva regla'}</h3>
        <label className="text-sm">Nombre<input required maxLength={100} className="mt-1 block w-full rounded border p-2" value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></label>
        <label className="text-sm">Prefijo del código<input required pattern="[a-zA-Z0-9]{1,10}" maxLength={10} className="mt-1 block w-full rounded border p-2" value={form.couponPrefix} onChange={e => setForm({ ...form, couponPrefix: e.target.value })} /></label>
        <label className="text-sm">Condición<select className="mt-1 block w-full rounded border p-2" value={form.triggerType} onChange={e => setForm({ ...form, triggerType: Number(e.target.value) })}><option value={1}>Primera compra: sin compras pagadas</option><option value={5}>Evento con fechas</option><option value={6}>Monto mínimo del carrito</option></select></label>
        <label className="text-sm">Tipo de descuento<select className="mt-1 block w-full rounded border p-2" value={form.discountType} onChange={e => setForm({ ...form, discountType: Number(e.target.value) })}><option value={1}>Porcentaje</option><option value={2}>Importe fijo</option></select></label>
        <label className="text-sm">Descuento<input type="number" required min="0.01" step="0.01" max={form.discountType === 1 ? 100 : undefined} className="mt-1 block w-full rounded border p-2" value={form.discountValue} onChange={e => setForm({ ...form, discountValue: Number(e.target.value) })} /></label>
        <label className="text-sm">Vigencia en días<input type="number" required min={1} max={365} className="mt-1 block w-full rounded border p-2" value={form.validityDays} onChange={e => setForm({ ...form, validityDays: Number(e.target.value) })} /></label>
        {form.triggerType === 6 && <label className="text-sm">Monto mínimo (S/)<input type="number" required min="0.01" step="0.01" className="mt-1 block w-full rounded border p-2" value={form.minimumPurchaseAmount} onChange={e => setForm({ ...form, minimumPurchaseAmount: Number(e.target.value) })} /></label>}
        {form.triggerType === 5 && <>{(['eventStartDate', 'eventEndDate'] as const).map(field => <label key={field} className="text-sm">{field === 'eventStartDate' ? 'Inicio del evento' : 'Fin del evento'}<input type="datetime-local" required className="mt-1 block w-full rounded border p-2" value={form[field]} onChange={e => setForm({ ...form, [field]: e.target.value })} /></label>)}</>}
        <div className="flex gap-3 sm:col-span-2"><button type="submit" disabled={saving} className="rounded bg-gray-900 px-4 py-2 font-bold text-white disabled:opacity-50">{saving ? 'Guardando…' : 'Guardar regla'}</button>{editing && <button type="button" onClick={() => { setForm(blank); setEditing(undefined); }}>Cancelar edición</button>}</div>
      </form>
    </div>}
  </section>;
}
