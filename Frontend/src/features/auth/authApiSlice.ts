import { apiSlice } from '@/app/apiSlice';
import { setCredentials } from './authSlice';export const authApiSlice = apiSlice.injectEndpoints({
  endpoints: (builder) => ({
    login: builder.mutation({
      query: (credentials) => ({
        url: '/Auth/login',
        method: 'POST',
        body: { ...credentials },
      }),
    }),
    register: builder.mutation({
      query: (userData) => ({
        url: '/Auth/register',
        method: 'POST',
        body: { ...userData },
      }),
    }),
    requestPhoneOtp: builder.mutation({
      query: (data: { phoneNumber: string; name?: string; email?: string }) => ({
        url: '/Auth/phone-otp/request',
        method: 'POST',
        body: { ...data },
      }),
    }),
    verifyPhoneOtp: builder.mutation({
      query: (data: { phoneNumber: string; code: string; name?: string; email?: string }) => ({
        url: '/Auth/phone-otp/verify',
        method: 'POST',
        body: { ...data },
      }),
    }),
    sendEmailVerification: builder.mutation({
      query: (data: { email: string }) => ({
        url: '/Auth/email-verification/send',
        method: 'POST',
        body: { ...data },
      }),
    }),
    verifyEmail: builder.mutation({
      query: (data: { email: string; token: string }) => ({
        url: '/Auth/email-verification/verify',
        method: 'POST',
        body: { ...data },
      }),
    }),
    forgotPassword: builder.mutation({
      query: (data: { email: string }) => ({
        url: '/Auth/forgot-password',
        method: 'POST',
        body: { ...data },
      }),
    }),
    verifyOtp: builder.mutation({
      query: (data: { email: string; code: string }) => ({
        url: '/Auth/verify-otp',
        method: 'POST',
        body: { ...data },
      }),
    }),
    resetPassword: builder.mutation({
      query: (data: { email: string; code: string; newPassword: string }) => ({
        url: '/Auth/reset-password',
        method: 'POST',
        body: { ...data },
      }),
    }),
    changePassword: builder.mutation<{ message: string }, { currentPassword: string; newPassword: string }>({
      query: body => ({ url: '/Auth/change-password', method: 'POST', body }),
    }),
    updateProfile: builder.mutation({
      query: (data: { name: string; age?: number; email: string }) => ({
        url: '/Auth/profile',
        method: 'PUT',
        body: { ...data },
      }),
    }),
    getMe: builder.query({
      query: () => '/Auth/me',
      providesTags: ['User'],
      async onQueryStarted(_arg, { dispatch, getState, queryFulfilled }) {
        const original = (getState() as unknown as { auth: { user: { userId: string } | null } }).auth.user?.userId;
        try {
          const { data } = await queryFulfilled;
          const current = (getState() as unknown as { auth: { token: string | null; user: { userId: string } | null } }).auth;
          if (current.token && original === current.user?.userId && data?.data?.userId === original) {
            dispatch(setCredentials({ user: data.data, accessToken: current.token, refreshToken: '' }));
          }
        } catch {
          // Ignore
        }
      },
    }),
  }),
});

export const {
  useLoginMutation,
  useRegisterMutation,
  useRequestPhoneOtpMutation,
  useVerifyPhoneOtpMutation,
  useSendEmailVerificationMutation,
  useVerifyEmailMutation,
  useForgotPasswordMutation,
  useVerifyOtpMutation,
  useResetPasswordMutation,
  useChangePasswordMutation,
  useUpdateProfileMutation,
  useGetMeQuery,
} = authApiSlice;
