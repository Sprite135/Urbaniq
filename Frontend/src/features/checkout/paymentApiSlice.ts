import { apiSlice } from '@/app/apiSlice';

// === Payment DTOs ===

export interface PaymentIntentResponse {
  statusCode: number;
  message: string;
  data: {
    clientSecret: string;
    paymentIntentId: string;
  };
}

interface CreatePaymentIntentRequest {
  orderId: string;
}

interface VerifyPaymentRequest {
  paymentIntentId: string;
  orderId: string;
}

export interface PaymentVerifyResponse {
  statusCode: number;
  message: string;
  data: {
    status: string;
    isSuccessful: boolean;
  };
}

export interface PaymentConfigResponse {
  publishableKey: string;
  mercadoPagoEnabled: boolean;
  mercadoPagoSandboxMode: boolean;
  mercadoPagoPublicKey: string;
  yapeSandboxEnabled: boolean;
}

export interface YapeSandboxResponse {
  paymentId: string;
  status: string;
  isSuccessful: boolean;
}

export interface ShippingConfig {
  limaMetropolitanaFee: number;
  provinceFee: number;
  freeShippingThreshold: number;
}

export interface MerchantOfflineMethod {
  phone: string;
  ownerName: string;
  qrImageUrl: string;
}

export interface MerchantMethodsResponse {
  yape: MerchantOfflineMethod;
  plin: MerchantOfflineMethod;
}

export interface UploadVoucherResponse {
  url: string;
}

// === Payment API (Stripe Integration) ===

export const paymentApiSlice = apiSlice.injectEndpoints({
  endpoints: (builder) => ({
    getShippingConfig: builder.query<ShippingConfig, void>({
      query: () => '/Payment/shipping-config',
    }),
    /** Gets Stripe browser configuration from the backend to avoid frontend/backend key mismatch */
    getPaymentConfig: builder.query<PaymentConfigResponse, void>({
      query: () => '/Payment/config',
    }),

    /** Returns merchant Yape/Plin details (phone, owner, QR) for offline payments */
    getMerchantMethods: builder.query<MerchantMethodsResponse, void>({
      query: () => '/Payment/merchant-methods',
    }),

    /** Uploads a payment voucher image and returns its public URL */
    uploadVoucher: builder.mutation<UploadVoucherResponse, FormData>({
      query: (formData) => ({
        url: '/Payment/upload-voucher',
        method: 'POST',
        body: formData,
      }),
    }),

    /** Creates a Stripe PaymentIntent for the given amount */
    createPaymentIntent: builder.mutation<PaymentIntentResponse, CreatePaymentIntentRequest>({
      query: (body) => ({
        url: '/Payment/create-intent',
        method: 'POST',
        body,
      }),
    }),

    createMercadoPagoCardPayment: builder.mutation<{ paymentId: string; status: string; isPaid: boolean; totalPrice: number }, {
      orderId: string;
      expectedAmount: number;
      token: string;
      paymentMethodId: string;
      installments: number;
      paymentType: string;
      email: string;
      identificationType?: string;
      identificationNumber?: string;
    }>({
      query: (body) => ({ url: '/Payment/mercadopago/card', method: 'POST', body }),
      invalidatesTags: ['Order'],
    }),

    createSandboxCardToken: builder.mutation<{ token: string }, void>({
      query: () => ({ url: '/Payment/mercadopago/card-sandbox-token', method: 'POST' }),
    }),

    createYapeSandboxPayment: builder.mutation<YapeSandboxResponse, { orderId: string; token: string; phoneNumber: string }>({
      query: (body) => ({
        url: '/Payment/mercadopago/yape-sandbox',
        method: 'POST',
        body,
      }),
    }),

    verifyMercadoPagoPayment: builder.mutation<{ status: string; isPaid: boolean }, { orderId: string; paymentId: string }>({
      query: (body) => ({ url: '/Payment/mercadopago/verify', method: 'POST', body }),
      invalidatesTags: ['Order'],
    }),

    /** Verifies a payment using its PaymentIntent ID */
    verifyPayment: builder.mutation<PaymentVerifyResponse, VerifyPaymentRequest>({
      query: (body) => ({
        url: '/Payment/verify',
        method: 'POST',
        body,
      }),
    }),
  }),
});

export const {
  useGetShippingConfigQuery,
  useGetPaymentConfigQuery,
  useGetMerchantMethodsQuery,
  useUploadVoucherMutation,
  useCreatePaymentIntentMutation,
  useCreateMercadoPagoCardPaymentMutation,
  useCreateSandboxCardTokenMutation,
  useCreateYapeSandboxPaymentMutation,
  useVerifyMercadoPagoPaymentMutation,
  useVerifyPaymentMutation,
} = paymentApiSlice;
