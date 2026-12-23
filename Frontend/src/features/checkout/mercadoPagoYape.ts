type YapeTokenResponse = { id?: string };

export type MercadoPagoCardData = {
  token: string;
  payment_method_id: string;
  installments: number;
  payer: { email: string; identification?: { type: string; number: string } };
};

export const mercadoPagoSandboxCard = {
  cardNumber: '5031755734530604',
  cardholderName: 'APRO',
  cardExpirationMonth: '11',
  cardExpirationYear: '2030',
  securityCode: '123',
  identificationType: 'DNI',
  identificationNumber: '12345678',
};

export const mercadoPagoSandboxPayer = {
  email: 'comprador.sandbox@example.com',
  identification: {
    type: mercadoPagoSandboxCard.identificationType,
    number: mercadoPagoSandboxCard.identificationNumber,
  },
};

type MercadoPagoInstance = {
  bricks: () => {
    create: (type: 'cardPayment', containerId: string, settings: {
      initialization: { amount: number; payer?: MercadoPagoCardData['payer'] };
      customization: {
        paymentMethods: { types: { excluded: string[] } };
        visual?: {
          style: {
            theme: 'default' | 'dark';
            customVariables: Record<string, string>;
          };
        };
      };
      callbacks: {
        onReady: () => void;
        onSubmit: (card: MercadoPagoCardData, additionalData?: { paymentTypeId?: string }) => Promise<void>;
        onError: (error: unknown) => void;
      };
    }) => Promise<{ unmount: () => void }>;
  };
  yape: (options: { phoneNumber: string; otp: string }) => {
    create: () => Promise<YapeTokenResponse>;
  };
};
type MercadoPagoConstructor = new (publicKey: string) => MercadoPagoInstance;

declare global {
  interface Window {
    MercadoPago?: MercadoPagoConstructor;
  }
}

let sdkPromise: Promise<void> | undefined;

const loadSdk = async (): Promise<void> => {
  if (window.MercadoPago) return;
  const pending = sdkPromise ??= new Promise((resolve, reject) => {
    const existing = document.querySelector<HTMLScriptElement>('script[data-mercadopago-sdk]');
    const script = existing ?? document.createElement('script');
    const fail = () => {
      window.clearTimeout(timeout);
      reject(new Error('No se pudo cargar MercadoPago.js.'));
    };
    const timeout = window.setTimeout(fail, 12_000);
    script.addEventListener('load', () => {
      window.clearTimeout(timeout);
      resolve();
    }, { once: true });
    script.addEventListener('error', fail, { once: true });
    if (!existing) {
      script.src = 'https://sdk.mercadopago.com/js/v2';
      script.async = true;
      script.dataset.mercadopagoSdk = 'true';
      document.head.appendChild(script);
    }
  });
  try {
    await pending;
  } catch (error) {
    if (sdkPromise === pending) {
      document.querySelector('script[data-mercadopago-sdk]')?.remove();
      sdkPromise = undefined;
    }
    throw error;
  }
};

export const loadMercadoPago = async (publicKey: string): Promise<MercadoPagoInstance> => {
  await loadSdk();
  if (!window.MercadoPago) throw new Error('MercadoPago.js no está disponible.');
  return new window.MercadoPago(publicKey);
};

export const createYapeSandboxToken = async (publicKey: string, phoneNumber: string, otp: string): Promise<string> => {
  const mercadoPago = await loadMercadoPago(publicKey);
  const result = await mercadoPago.yape({ phoneNumber, otp }).create();
  if (!result.id) throw new Error('Mercado Pago no devolvió un token de Yape.');
  return result.id;
};
