import React from 'react';
import { useGetAvailableCouponsQuery, useClaimAutomaticCouponsMutation } from './couponApiSlice';
import { toast } from 'react-toastify';
import { getApiErrorMessage } from '@/app/apiError';
import { Tag, Clock, DollarSign, Percent } from 'lucide-react';

const AvailableCoupons: React.FC<{ cartTotal: number }> = ({ cartTotal }) => {
  const { data: availableCoupons, isLoading, isError, refetch } = useGetAvailableCouponsQuery({ cartTotal }, { skip: cartTotal === 0 });

  const [claim, { isLoading: claiming }] = useClaimAutomaticCouponsMutation();
  const claimButton = <button type="button" disabled={claiming} className="my-2 rounded border px-3 py-2 text-sm font-semibold disabled:opacity-50"
    onClick={async () => { try { const codes = await claim().unwrap(); toast.info(codes.length ? 'Beneficios revisados. Consulta tus cupones disponibles.' : 'No hay nuevos beneficios para esta cuenta.'); }
      catch (error) { toast.error(getApiErrorMessage(error, 'No se pudieron revisar tus beneficios')); } }}>
    {claiming ? 'Revisando…' : 'Revisar beneficios automáticos'}
  </button>;
  if (isLoading) {
    return (
      <div className="flex items-center justify-center p-4">
        <div className="h-5 w-5 animate-spin rounded-full border-2 border-[#9d731e] border-t-transparent" />
      </div>
    );
  }

  if (isError) return <div role="alert" className="p-4 text-sm">No pudimos consultar tus cupones. <button type="button" className="underline" onClick={() => { void refetch(); }}>Volver a intentar</button></div>;

  if (!availableCoupons || availableCoupons.length === 0) {
    return (
      <div className="p-4 text-center text-sm text-[#7c7467]">
        No hay cupones disponibles para tu carrito actual.
        <div>{claimButton}</div>
      </div>
    );
  }

  return (
    <div className="space-y-3">
      {claimButton}
      <h4 className="text-xs font-black uppercase tracking-[0.18em] text-[#514b43] dark:text-[#9a9388]">Cupones disponibles para ti</h4>
      {availableCoupons.map((coupon) => (
        <div key={coupon.couponId} className="border border-[#d8cdbb] bg-[#f3ecdf] p-4 rounded-lg dark:border-[#33363d] dark:bg-[#16181d]">
          <div className="flex items-start justify-between gap-3">
            <div className="flex-1">
              <div className="flex items-center gap-2 mb-2">
                <Tag className="h-4 w-4 text-[#9d731e]" />
                <span className="text-sm font-bold text-[#111827] dark:text-[#ece7dd]">{coupon.code}</span>
              </div>

              <div className="flex items-center gap-2 text-sm">
                {coupon.discountType === 1 ? (
                  <>
                    <Percent className="h-3 w-3 text-[#7c7467] dark:text-[#9a9388]" />
                    <span className="font-semibold text-[#111827] dark:text-[#ece7dd]">{coupon.value}% de descuento</span>
                  </>
                ) : coupon.discountType === 2 ? (
                  <>
                    <DollarSign className="h-3 w-3 text-[#7c7467] dark:text-[#9a9388]" />
                    <span className="font-semibold text-[#111827] dark:text-[#ece7dd]">S/ {coupon.value} de descuento</span>
                  </>
                ) : (
                  <span className="font-semibold text-[#111827] dark:text-[#ece7dd]">Descuento especial</span>
                )}
              </div>

              {coupon.minOrderAmount && (
                <p className="mt-1 text-xs text-[#7c7467] dark:text-[#9a9388]">
                  Mínimo: S/ {coupon.minOrderAmount.toLocaleString('es-PE', { minimumFractionDigits: 2 })}
                </p>
              )}

              <div className="flex items-center gap-1 mt-2 text-xs text-[#7c7467] dark:text-[#9a9388]">
                <Clock className="h-3 w-3" />
                <span>Válido hasta: {new Date(coupon.endDate).toLocaleDateString('es-PE')}</span>
              </div>
            </div>

            <button
              onClick={() => {
                // Copy coupon code to clipboard
                navigator.clipboard.writeText(coupon.code);
                // Could also trigger a toast notification
              }}
              className="shrink-0 p-2 bg-white border border-[#d8cdbb] rounded-md hover:bg-[#ece7dd] transition-colors dark:bg-[#0e0f12] dark:border-[#33363d] dark:hover:bg-[#26282e]"
              title="Copiar código"
            >
              <Tag className="h-4 w-4 text-[#9d731e]" />
            </button>
          </div>
        </div>
      ))}
    </div>
  );
};

export default AvailableCoupons;
