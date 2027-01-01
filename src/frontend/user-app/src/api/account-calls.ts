import { useMutation, useQueryClient } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { useRef } from "react";
import {
  getForgotPasswordMutationOptions,
  getGoogleSignUpMutationOptions,
  getGoogleStartMutationOptions,
  getGoogleUnlinkMutationOptions,
  getRemovePasswordMutationOptions,
  getResendVerificationMutationOptions,
  getResetPasswordMutationOptions,
  getSetLanguageMutationOptions,
  getSetPasswordMutationOptions,
  getSignInMutationOptions,
  getSignOutMutationOptions,
  getSignUpMutationOptions,
  getVerifyEmailMutationOptions,
  googleSignUp,
  googleUnlink,
  removePassword,
  setPassword,
  signOut,
} from "./generated/endpoints/account/account";
import type { GoogleSignUpRequestDto } from "./generated/model/google-sign-up-request-dto.zod";
import type { SetPasswordRequestDto } from "./generated/model/set-password-request-dto.zod";
import { sessionQueryOptions } from "./session-query";
import type { SessionResponseDto } from "./session-query";

export type { ForgotPasswordRequestDto } from "./generated/model/forgot-password-request-dto.zod";
export type { GoogleSignUpRequestDto } from "./generated/model/google-sign-up-request-dto.zod";
export type { GoogleStartRequestDto } from "./generated/model/google-start-request-dto.zod";
export type { GoogleStartResponseDto } from "./generated/model/google-start-response-dto.zod";
export type { ResendVerificationRequestDto } from "./generated/model/resend-verification-request-dto.zod";
export type { ResetPasswordRequestDto } from "./generated/model/reset-password-request-dto.zod";
export type { SetLanguageRequestDto } from "./generated/model/set-language-request-dto.zod";
export type { SetPasswordRequestDto } from "./generated/model/set-password-request-dto.zod";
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
 * @returns A promise that settles when the new answer is in the cache, and rejects with the error of the session
 * request when that request failed.
 */
const askSessionAgain = async (queryClient: QueryClient): Promise<void> => {
  const options = sessionQueryOptions();
  await queryClient.cancelQueries({ queryKey: options.queryKey, exact: true });
  await queryClient.invalidateQueries({ queryKey: options.queryKey, exact: true, refetchType: "none" });
  await queryClient.query(options);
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
 * The last call of each query client whose answer writes or deletes the session cookie; it settles with the call
 * and never rejects.
 */
const lastCookieCalls = new WeakMap<QueryClient, Promise<unknown>>();

/**
 * Sends a call whose answer writes or deletes the session cookie once every such call before it has its answer. The
 * server writes the cookie again after a change of a way in, and a sign-out deletes it. Were the two sent together,
 * the answer of the change could arrive last and leave the browser signed in after the app said signed out. So the
 * sign-out and the three changes of a way in go through here, one after another, whatever screen sends them.
 *
 * @param queryClient - The query client of the app.
 * @param send - Sends the request.
 * @returns A promise that settles as the request does.
 */
const sendInTurn = (queryClient: QueryClient, send: () => Promise<void>): Promise<void> => {
  const turn = lastCookieCalls.get(queryClient) ?? Promise.resolve();
  const sent = turn.then(send);
  lastCookieCalls.set(
    queryClient,
    sent.catch(() => undefined),
  );
  return sent;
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
 * it reports success, so the header and the guards follow at once. When that session request fails, the call
 * rejects with the error of the session request: the server did sign the user in, but the app does not know it, so
 * the page of a visitor stays, and the form has to say that something went wrong and that the user may try again.
 * The cached session answer is not changed: it keeps what it held, with the error of the request, and stays stale,
 * so the next reader asks again. A second sign-in after that is harmless. A refused sign-in rejects with one of the
 * api module's errors, asks nothing and leaves the session as it was. The call is not retried.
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
 * one of the api module's errors and leaves the session as it was. The call is not retried. While a change of a way
 * in runs, the sign-out is sent after the answer of the change, because that answer writes the session cookie.
 *
 * @returns The mutation.
 */
export const useSignOut = () => {
  const queryClient = useQueryClient();
  return useMutation({
    ...getSignOutMutationOptions<Error>(),
    ...sentOnce,
    mutationFn: () => sendInTurn(queryClient, () => signOut()),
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
    onSuccess: () => askSessionAgain(queryClient).catch(() => setSignedOut(queryClient)),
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

/**
 * The call of the `googleStart` operation, as a mutation whose variables are `{ data }` with the purpose of the trip
 * and, when the page holds one, the path to return to. It resolves with the answer of the server, whose `address`
 * is the page of the sign-in provider, and rejects with one of the api module's errors. The caller hands that
 * address to the function of `useLeaveForProvider` and to nothing else. The call is not retried and changes nothing
 * the app caches: the session changes only when the browser comes back from the provider.
 *
 * @returns The mutation.
 */
export const useGoogleStart = () => useMutation({ ...getGoogleStartMutationOptions<Error>(), ...sentOnce });

/**
 * How far one Google sign-up of a page has come.
 */
interface GoogleSignUpProgress {
  /** Whether the server accepted the sign-up, so the account exists and the sign-up is never sent again. */
  isAccepted: boolean;

  /** The call that runs now, which a second call joins; nothing while none runs. */
  running: Promise<void> | undefined;
}

/**
 * Runs what is left of a Google sign-up: the sign-up request, unless the server accepted it before, and then the
 * session request.
 *
 * @param progress - How far the sign-up has come; it is marked as accepted when the server accepts it.
 * @param queryClient - The query client that holds the session answer.
 * @param data - What the sign-up request carries.
 * @returns A promise that settles when the session answer is in the cache, and rejects with the error of the
 * request that failed.
 */
const finishGoogleSignUp = async (
  progress: GoogleSignUpProgress,
  queryClient: QueryClient,
  data: GoogleSignUpRequestDto,
): Promise<void> => {
  if (!progress.isAccepted) {
    await googleSignUp(data);
    progress.isAccepted = true;
  }
  await askSessionAgain(queryClient);
};

/**
 * The call of the `googleSignUp` operation, as a mutation whose variables are `{ data }` with the acceptance of the
 * documents, their two version names and the interface language. It carries no address and nothing of the Google
 * account: the server reads both from its own cookie. The server makes the account and signs the visitor in, so
 * after it the call asks the session again and waits for the answer before it reports success, as the sign-in does.
 * A refused sign-up rejects with one of the api module's errors, asks nothing and leaves the session as it was. The
 * call is not retried.
 *
 * A sign-up is sent once. A second call while the first runs sends nothing and ends as the first does. When the
 * server accepted the sign-up and the session request after it failed, the call rejects with the error of the
 * session request, and the cached session answer stays as it was and stale. The account exists by then, so every
 * later call of the same page sends no sign-up and only asks the session again. The hook keeps that for as long as
 * the part that called it is mounted; a sign-up the server refused is sent again by the next call.
 *
 * @returns The mutation.
 */
export const useGoogleSignUp = () => {
  const queryClient = useQueryClient();
  const progressRef = useRef<GoogleSignUpProgress>({ isAccepted: false, running: undefined });

  return useMutation({
    ...getGoogleSignUpMutationOptions<Error>(),
    ...sentOnce,
    mutationFn: ({ data }: { readonly data: GoogleSignUpRequestDto }): Promise<void> => {
      const progress = progressRef.current;
      progress.running ??= finishGoogleSignUp(progress, queryClient, data).finally(() => {
        progress.running = undefined;
      });
      return progress.running;
    },
  });
};

/**
 * Sends a call, unless the same call of the same hook still runs: then nothing is sent, and the caller gets the
 * promise of the running call.
 *
 * @param runningRef - The ref of the hook that holds the running call, or nothing while none runs.
 * @param send - Sends the request.
 * @returns A promise that settles as the request does.
 */
const sendUnlessRunning = (
  runningRef: { current: Promise<void> | undefined },
  send: () => Promise<void>,
): Promise<void> => {
  runningRef.current ??= send().finally(() => {
    runningRef.current = undefined;
  });
  return runningRef.current;
};

/**
 * The call of the `setPassword` operation, as a mutation whose variables are `{ data }` with the new password and
 * nothing else. It needs a session and gives the account a password when it has none. It resolves with nothing and
 * rejects with one of the api module's errors: the field errors of the new password, the code
 * `PasswordAlreadySet` when the account has a password by now, or the code of a reached limit. A second call while
 * the first runs sends nothing and ends as the first does. The call is not retried. While a sign-out or another
 * change of a way in runs, it is sent after the answer of that call.
 *
 * The call touches neither the session nor the ways in. The server keeps this browser signed in, and the section
 * of the account page asks for the ways in again itself, with `askSignInMethodsAgain`, so it can show its failed
 * state when that request fails.
 *
 * @returns The mutation.
 */
export const useSetPassword = () => {
  const queryClient = useQueryClient();
  const runningRef = useRef<Promise<void> | undefined>(undefined);
  return useMutation({
    ...getSetPasswordMutationOptions<Error>(),
    ...sentOnce,
    mutationFn: ({ data }: { readonly data: SetPasswordRequestDto }): Promise<void> =>
      sendUnlessRunning(runningRef, () => sendInTurn(queryClient, () => setPassword(data))),
  });
};

/**
 * The call of the `removePassword` operation, as a mutation with no variables and no request body. It needs a
 * session and takes the password from the account. It resolves with nothing and rejects with one of the api
 * module's errors, with the code `LastSignInMethod` when the password is the only way into the account. A second
 * call while the first runs sends nothing and ends as the first does. The call is not retried, it waits for its turn
 * as {@link useSetPassword} does, and like that call it touches neither the session nor the ways in.
 *
 * @returns The mutation.
 */
export const useRemovePassword = () => {
  const queryClient = useQueryClient();
  const runningRef = useRef<Promise<void> | undefined>(undefined);
  return useMutation({
    ...getRemovePasswordMutationOptions<Error>(),
    ...sentOnce,
    mutationFn: (): Promise<void> =>
      sendUnlessRunning(runningRef, () => sendInTurn(queryClient, () => removePassword())),
  });
};

/**
 * The call of the `googleUnlink` operation, as a mutation with no variables and no request body. It needs a session
 * and takes the Google account from the account. It resolves with nothing and rejects with one of the api module's
 * errors, with the code `LastSignInMethod` when Google is the only way into the account. A second call while the
 * first runs sends nothing and ends as the first does. The call is not retried, it waits for its turn as
 * {@link useSetPassword} does, and like that call it touches neither the session nor the ways in.
 *
 * @returns The mutation.
 */
export const useGoogleUnlink = () => {
  const queryClient = useQueryClient();
  const runningRef = useRef<Promise<void> | undefined>(undefined);
  return useMutation({
    ...getGoogleUnlinkMutationOptions<Error>(),
    ...sentOnce,
    mutationFn: (): Promise<void> => sendUnlessRunning(runningRef, () => sendInTurn(queryClient, () => googleUnlink())),
  });
};
