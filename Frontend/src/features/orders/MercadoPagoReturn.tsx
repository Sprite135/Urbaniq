import { useEffect, useRef } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useVerifyMercadoPagoPaymentMutation } from '../checkout/paymentApiSlice';

export default function MercadoPagoReturn({ orderId }: { orderId: string }) {
  const [params] = useSearchParams();
  const paymentId = params.get('payment_id') || params.get('collection_id') || '';
  const [verify, result] = useVerifyMercadoPagoPaymentMutation();
  const started = useRef('');
  const valid = /^(?:\d{1,30}|ORD[A-Z0-9]{1,45})$/.test(paymentId);
  useEffect(() => {
    const key = `${orderId}:${paymentId}`;
    if (!valid || started.current === key) return;
    started.current = key;
    void verify({ orderId, paymentId });
  }, [orderId, paymentId, valid, verify]);
  if (!valid) return null;
  return <div role="status" className="mb-4 rounded-lg border border-[#d7b46a] bg-[#f8f5ee] p-4 text-sm text-[#111827]">
    {result.isLoading || result.isUninitialized ? 'Consultando el pago con Mercado Pago…' :
      result.isError ? <>No pudimos verificar el pago. <button type="button" className="font-bold underline" onClick={() => { void verify({ orderId, paymentId }); }}>Volver a comprobar</button></> :
      result.data?.isPaid ? 'Mercado Pago confirmó el pago de este pedido.' : <>El pago todavía no está confirmado. <button type="button" className="font-bold underline" onClick={() => { void verify({ orderId, paymentId }); }}>Volver a comprobar</button></>}
  </div>;
}
