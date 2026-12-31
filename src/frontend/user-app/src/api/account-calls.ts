import { useMutation } from "@tanstack/react-query";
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

const notBuilt = (): Promise<never> => Promise.reject(new Error("The account calls are not built yet."));

/**
 * The sign-up call. Not built yet.
 *
 * @returns A mutation that rejects.
 */
export const useSignUp = () => useMutation({ ...getSignUpMutationOptions<Error>(), mutationFn: notBuilt });

/**
 * The call that verifies an address. Not built yet.
 *
 * @returns A mutation that rejects.
 */
export const useVerifyEmail = () => useMutation({ ...getVerifyEmailMutationOptions<Error>(), mutationFn: notBuilt });

/**
 * The call that sends the verification e-mail again. Not built yet.
 *
 * @returns A mutation that rejects.
 */
export const useResendVerification = () =>
  useMutation({ ...getResendVerificationMutationOptions<Error>(), mutationFn: notBuilt });

/**
 * The sign-in call. Not built yet.
 *
 * @returns A mutation that rejects.
 */
export const useSignIn = () => useMutation({ ...getSignInMutationOptions<Error>(), mutationFn: notBuilt });

/**
 * The sign-out call. Not built yet.
 *
 * @returns A mutation that rejects.
 */
export const useSignOut = () => useMutation({ ...getSignOutMutationOptions<Error>(), mutationFn: notBuilt });

/**
 * The call that asks for a reset link. Not built yet.
 *
 * @returns A mutation that rejects.
 */
export const useForgotPassword = () =>
  useMutation({ ...getForgotPasswordMutationOptions<Error>(), mutationFn: notBuilt });

/**
 * The call that sets a new password. Not built yet.
 *
 * @returns A mutation that rejects.
 */
export const useResetPassword = () =>
  useMutation({ ...getResetPasswordMutationOptions<Error>(), mutationFn: notBuilt });

/**
 * The call that saves the language of the account. Not built yet.
 *
 * @returns A mutation that rejects.
 */
export const useSetLanguage = () => useMutation({ ...getSetLanguageMutationOptions<Error>(), mutationFn: notBuilt });
