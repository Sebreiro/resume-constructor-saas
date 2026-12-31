import { useMutation, useQueryClient } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import {
  getForgotPasswordMutationOptions,
  getResendVerificationMutationOptions,
  getResetPasswordMutationOptions,
  getSetLanguageMutationOptions,
  getSignInMutationOptions,
  getSignOutMutationOptions,
  getSignUpMutationOptions,
  getVerifyEmailMutationOptions,
} from "./generated/endpoints/account/account";
import { sessionQueryOptions } from "./session-query";
import type { SessionResponseDto } from "./session-query";

export type { ForgotPasswordRequestDto } from "./generated/model/forgot-password-request-dto.zod";
export type { ResendVerificationRequestDto } from "./generated/model/resend-verification-request-dto.zod";
export type { ResetPasswordRequestDto } from "./generated/model/reset-password-request-dto.zod";
export type { SetLanguageRequestDto } from "./generated/model/set-language-request-dto.zod";
export type { SignInRequestDto } from "./generated/model/sign-in-request-dto.zod";
export type { SignUpRequestDto } from "./generated/model/sign-up-request-dto.zod";
export type { VerifyEmailRequestDto } from "./generated/model/verify-email-request-dto.zod";

/**
 * What every account call has in common. A call is sent once: a request that changes something is never repeated by
 * itself. A settled call is dropped from the mutation cache as soon as no screen reads it, so the password, the
 * token or the address of its request stays in no cache.
 */
const sentOnce = { retry: false, gcTime: 0 } as const;

const signedOutSession: SessionResponseDto = { state: "SignedOut" };

/**
 * Asks the session again and waits for the answer. A session request that still runs is ended first, because its
 * answer may be older than the call that changed the session. The cached answer is marked stale before the new
 * request, so it stays stale when the request fails and the next reader asks again.
 *
 * @param queryClient - The query client that holds the session answer.
 * @returns `true` when the new answer is in the cache, `false` when the request failed.
 */
const askSessionAgain = async (queryClient: QueryClient): Promise<boolean> => {
  const options = sessionQueryOptions();
  await queryClient.cancelQueries({ queryKey: options.queryKey, exact: true });
  await queryClient.invalidateQueries({ queryKey: options.queryKey, exact: true, refetchType: "none" });
  return queryClient.query(options).then(
    () => true,
    () => false,
  );
};

/**
 * Sets the cached session answer to signed out, with no request. A session request that still runs is ended first,
 * so its late answer cannot bring the session back.
 *
 * @param queryClient - The query client that holds the session answer.
 * @returns A promise that settles when the answer is in the cache.
 */
const setSignedOut = async (queryClient: QueryClient): Promise<void> => {
  const { queryKey } = sessionQueryOptions();
  await queryClient.cancelQueries({ queryKey, exact: true });
  queryClient.setQueryData(queryKey, signedOutSession);
};

/**
 * The call of the `signUp` operation, as a mutation whose variables are `{ data }` with the generated request type.
 * It resolves with nothing and rejects with one of the api module's errors, which carries the problem code and the
 * field errors when the server sent them. It is not retried and does not touch the session: a new account has to
 * verify its address before it can sign in.
 *
 * @returns The mutation.
 */
export const useSignUp = () => useMutation({ ...getSignUpMutationOptions<Error>(), ...sentOnce });

/**
 * The call of the `verifyEmail` operation, as a mutation whose variables are `{ data }` with the account id and the
 * token of the link. It resolves with nothing and rejects with one of the api module's errors. It is not retried
 * and does not touch the session: a verified address signs nobody in.
 *
 * @returns The mutation.
 */
export const useVerifyEmail = () => useMutation({ ...getVerifyEmailMutationOptions<Error>(), ...sentOnce });

/**
 * The call of the `resendVerification` operation, as a mutation whose variables are `{ data }` with the address. It
 * resolves with nothing and rejects with one of the api module's errors. It is not retried and does not touch the
 * session.
 *
 * @returns The mutation.
 */
export const useResendVerification = () =>
  useMutation({ ...getResendVerificationMutationOptions<Error>(), ...sentOnce });

/**
 * The call of the `signIn` operation, as a mutation whose variables are `{ data }` with the address and the
 * password. After the server accepted the sign-in, the call asks the session again and waits for the answer before
 * it reports success, so the header and the guards follow at once. When that session request fails, the call still
 * reports success, because the server did sign the user in; the failure is the error of the session query, and the
 * session stays stale. A refused sign-in rejects with one of the api module's errors, asks nothing and leaves the
 * session as it was. The call is not retried.
 *
 * @returns The mutation.
 */
export const useSignIn = () => {
  const queryClient = useQueryClient();
  return useMutation({
    ...getSignInMutationOptions<Error>(),
    ...sentOnce,
    onSuccess: () => askSessionAgain(queryClient),
  });
};

/**
 * The call of the `signOut` operation, as a mutation with no variables. After the server ended the session, the
 * call sets the cached session answer to signed out, with no further request. A sign-out that fails rejects with
 * one of the api module's errors and leaves the session as it was. The call is not retried.
 *
 * @returns The mutation.
 */
export const useSignOut = () => {
  const queryClient = useQueryClient();
  return useMutation({
    ...getSignOutMutationOptions<Error>(),
    ...sentOnce,
    onSuccess: () => setSignedOut(queryClient),
  });
};

/**
 * The call of the `forgotPassword` operation, as a mutation whose variables are `{ data }` with the address. It
 * resolves with nothing and rejects with one of the api module's errors. It is not retried and does not touch the
 * session.
 *
 * @returns The mutation.
 */
export const useForgotPassword = () => useMutation({ ...getForgotPasswordMutationOptions<Error>(), ...sentOnce });

/**
 * The call of the `resetPassword` operation, as a mutation whose variables are `{ data }` with the account id and
 * the token of the link and the new password. The server's answer to a reset ends the session of this browser, so
 * after it the call asks the session again and waits for the answer, which reads signed out, before it reports
 * success. When that session request fails, the call sets the cached session answer to signed out. A refused reset
 * rejects with one of the api module's errors and leaves the session as it was. The call is not retried.
 *
 * @returns The mutation.
 */
export const useResetPassword = () => {
  const queryClient = useQueryClient();
  return useMutation({
    ...getResetPasswordMutationOptions<Error>(),
    ...sentOnce,
    onSuccess: async () => {
      if (!(await askSessionAgain(queryClient))) {
        await setSignedOut(queryClient);
      }
    },
  });
};

/**
 * The call of the `setLanguage` operation, as a mutation whose variables are `{ data }` with the language. It needs
 * a session and saves the language to the account. It resolves with nothing and rejects with one of the api
 * module's errors. It is not retried and does not touch the session: the cached answer keeps the language it was
 * read with.
 *
 * @returns The mutation.
 */
export const useSetLanguage = () => useMutation({ ...getSetLanguageMutationOptions<Error>(), ...sentOnce });
