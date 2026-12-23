import { useEffect, useId, useRef, useState } from 'react';
import { loadMercadoPago, mercadoPagoSandboxPayer } from '../mercadoPagoYape';
import type { MercadoPagoCardData } from '../mercadoPagoYape';

interface Props {
  publicKey: string;
  amount: number;
  sandboxMode?: boolean;
  onSubmit: (card: MercadoPagoCardData & { paymentType: string }) => Promise<void>;
}

const cardPalettes = {
  dark: {
    formBackgroundColor: '#16181d',
    inputBackgroundColor: '#0e0f12',
    textPrimaryColor: '#ece7dd',
    textSecondaryColor: '#bbb3a7',
    outlinePrimaryColor: '#635b50',
    outlineSecondaryColor: '#c9a756',
    baseColor: '#c9a756',
    baseColorFirstVariant: '#dbc493',
    baseColorSecondVariant: '#b68a2c',
    buttonTextColor: '#18130b',
    errorColor: '#fda4af',
  },
  default: {
    formBackgroundColor: '#ffffff',
    inputBackgroundColor: '#ffffff',
    textPrimaryColor: '#111827',
    textSecondaryColor: '#4b5563',
    outlinePrimaryColor: '#858076',
    outlineSecondaryColor: '#9d731e',
    baseColor: '#111827',
    baseColorFirstVariant: '#1f2740',
    baseColorSecondVariant: '#374151',
    buttonTextColor: '#ffffff',
    errorColor: '#b91c1c',
  },
};

export default function MercadoPagoCardForm({ publicKey, amount, sandboxMode = false, onSubmit }: Props) {
  const id = useId();
  const host = useRef<HTMLDivElement>(null);
  const submit = useRef(onSubmit);
  const [ready, setReady] = useState(false);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const generation = useRef(0);
  const theme = document.documentElement.classList.contains('dark') ? 'dark' : 'default';

  useEffect(() => { submit.current = onSubmit; }, [onSubmit]);

  useEffect(() => {
    const target = document.createElement('div');
    target.id = `mercado-pago-card-${id}-${++generation.current}`;
    host.current?.appendChild(target);
    let active = true;
    let controller: { unmount: () => void } | undefined;
    const reportFailure = () => {
      window.clearTimeout(loadTimeout);
      if (active) setFailed(true);
    };
    const loadTimeout = window.setTimeout(reportFailure, 20_000);

    void (async () => {
      try {
        const mercadoPago = await loadMercadoPago(publicKey);
        if (!active) return;
        controller = await mercadoPago.bricks().create('cardPayment', target.id, {
          initialization: { amount, ...(sandboxMode && { payer: mercadoPagoSandboxPayer }) },
          customization: {
            paymentMethods: { types: { excluded: ['prepaid_card'] } },
            visual: {
              style: {
                theme,
                customVariables: {
                  ...cardPalettes[theme],
                  borderRadiusSmall: '2px',
                  borderRadiusMedium: '2px',
                  borderRadiusLarge: '2px',
                  inputVerticalPadding: '12px',
                  inputHorizontalPadding: '12px',
                  formPadding: '0px',
                },
              },
            },
          },
          callbacks: {
            onReady: () => {
              window.clearTimeout(loadTimeout);
              if (active) {
                setReady(true);
                setFailed(false);
              }
            },
            onSubmit: (card, additionalData) => {
              if (!active) return Promise.reject(new Error('El formulario ya no está activo.'));
              const paymentType = additionalData?.paymentTypeId;
              if (paymentType !== 'credit_card' && paymentType !== 'debit_card')
                return Promise.reject(new Error('Mercado Pago no identificó el tipo de tarjeta.'));
              return submit.current({ ...card, paymentType });
            },
            onError: reportFailure,
          },
        });
        if (!active) controller.unmount();
      } catch {
        reportFailure();
      }
    })();

    return () => {
      active = false;
      window.clearTimeout(loadTimeout);
      controller?.unmount();
      target.remove();
    };
  }, [amount, attempt, id, publicKey, sandboxMode, theme]);

  return (
    <section
      aria-label="Pago con tarjeta de Mercado Pago"
      className="min-w-0 border border-gray-100 bg-white p-4 font-sans sm:p-6 dark:border-[#26282e] dark:bg-[#16181d]"
    >
      {failed ? (
        <div role="alert" className="space-y-3 text-sm text-red-800 dark:text-rose-300">
          <p>No se pudo cargar el formulario de tarjeta.</p>
          <button type="button" className="font-semibold text-[#7d5716] underline underline-offset-4 dark:text-[#dbc493]" onClick={() => {
            setFailed(false);
            setReady(false);
            setAttempt((value) => value + 1);
          }}>Volver a cargar</button>
        </div>
      ) : !ready && <p role="status" className="text-sm text-gray-600 dark:text-[#bbb3a7]">Cargando formulario de tarjeta…</p>}
      <div
        ref={host}
        hidden={failed}
        className="[&_button[type=submit]]:mt-4 max-sm:[&_button[type=submit]]:w-full"
      />
    </section>
  );
}
