import { useQuery, useQueryClient } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import type { RefObject } from "react";
import {
  askSignInMethodsAgain,
  signInMethodsQueryOptions,
  toRequestDisplayState,
  useRemovePassword,
  useSetPassword,
} from "@/api";
import type { LeaveForProvider, ProblemCode, SignInMethodsResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { toFormProblem } from "./form-texts";
import type { AccountPage } from "./form-texts";
import { useFormRequest, useProblemProps } from "./use-form-request";
import type { FormRequestOutcome } from "./use-form-request";

/**
 * What a status block knows of a request that a page or a section asks on its own, with no press of the user: the
 * session of the account page, and the ways in of its section.
 */
export interface AskedRequest {
  /**
   * The error the last request ended with, kept while it is asked again; `undefined` while no request has failed.
   */
  readonly failure: Error | undefined;

  /** How many of the requests have failed so far: the alert key of the problem. */
  readonly failedTimes: number;

  /** Whether a request runs. */
  readonly isAsking: boolean;
}

/**
 * The key of the text a status block shows while its request runs, in the `account` translation files.
 */
export type CheckingKey = "account.checking" | "waysIn.checking";

/**
 * What the section "Ways to sign in" gives its Password row: the message of the row and its two changes.
 */
export interface PasswordWayIn {
  /** The two props of the row's form message, with every text in the active language. */
  readonly message: FormMessageProps;

  /**
   * Gives the account a password and asks for the ways in again. It starts nothing while a request of the section
   * runs, and answers `undefined` then.
   */
  readonly add: (newPassword: string) => Promise<FormRequestOutcome<unknown> | undefined>;

  /** Takes the password from the account and asks for the ways in again; nothing while a request runs. */
  readonly remove: () => void;

  /** Removes the row's message, after a check of the browser failed. */
  readonly clearMessage: () => void;
}

/**
 * What the section "Ways to sign in" gives its Google row: the message of the row and its two actions.
 */
export interface GoogleWayIn {
  /** The two props of the row's form message, with every text in the active language. */
  readonly message: FormMessageProps;

  /**
   * Starts the trip to Google that connects a Google account, and hands the address the server answers to the given
   * function, which a part reads from `useLeaveForProvider`. It starts nothing while a request of the section runs.
   */
  readonly connect: (leaveForProvider: LeaveForProvider) => void;

  /** Takes the Google account from the account and asks for the ways in again; nothing while a request runs. */
  readonly disconnect: () => void;
}

/**
 * What {@link useWaysIn} gives the section "Ways to sign in".
 */
export interface WaysIn {
  /**
   * The ways in the account has; `undefined` while they are not known and after a request for them failed, so the
   * section never shows rows that are known to be old.
   */
  readonly ways: SignInMethodsResponseDto | undefined;

  /** What the status block of the section knows of the request for the ways in. */
  readonly asked: AskedRequest;

  /** Whether a request of the section runs: the one for the ways in, or a change of a row. */
  readonly isBusy: boolean;

  /** The ref of the heading of the section, which takes focus after a change. */
  readonly headingRef: RefObject<HTMLHeadingElement | null>;

  /** Asks for the ways in again after a request for them failed; nothing while a request for them runs. */
  readonly tryAgain: () => void;

  /** The message of the Password row and its two changes. */
  readonly password: PasswordWayIn;

  /** The message of the Google row and its two actions. */
  readonly google: GoogleWayIn;
}

/**
 * What every row of the section shares: the heading that takes focus, and the mark of the one running change.
 */
interface SectionParts {
  /** The ref of the heading of the section. */
  readonly headingRef: RefObject<HTMLHeadingElement | null>;

  /** Whether a change of a row runs. The section sends one change at a time. */
  readonly isChangingRef: RefObject<boolean>;
}

const waysInKey = signInMethodsQueryOptions().queryKey;

/**
 * The codes of a refusal that says the ways in on the page are old: the server knows another state of the account.
 */
const oldWaysInCodes: readonly ProblemCode[] = ["LastSignInMethod", "PasswordAlreadySet"];

const saysWaysInAreOld = (error: unknown): boolean => {
  const shown = toRequestDisplayState(error, "failed");
  return shown.kind === "problem" && oldWaysInCodes.includes(shown.code);
};

/**
 * Asks for the ways in again and waits for the answer. A request that fails is not an error here: the query holds
 * the failure, and the section shows its failed state for it.
 *
 * @param queryClient - The query client of the app.
 * @returns A promise that settles when the request ended.
 */
const readAgain = (queryClient: QueryClient): Promise<void> =>
  askSignInMethodsAgain(queryClient).catch(() => undefined);

/**
 * Keeps the error of a query while the query asks again. A query that failed with no answer loses its error as
 * soon as it is asked again, and the block would fall back to its first look and drop the button that has keyboard
 * focus. The kept error is dropped when the query rests without one.
 *
 * @param error - The error the query holds now, or `null`.
 * @param isAsking - Whether a request of the query runs.
 * @returns The error the query holds now, else the last one while a request runs, else `undefined`.
 */
export const useKeptFailure = (error: Error | null, isAsking: boolean): Error | undefined => {
  const [kept, setKept] = useState<Error>();
  const failure = error ?? (isAsking ? kept : undefined);

  if (failure !== kept) {
    setKept(failure);
  }
  return failure;
};

/**
 * Builds the two props of the form message of a status block, in the active language: the checking text while the
 * answer is not known or is asked again, and else the problem of the failed request. The problem is the shared text
 * of the request kind, with the trace id line when the server sent a trace id; an aborted request is shown as a
 * failed one, so the block never waits without a way on. Neither the title nor the detail of a problem is shown.
 *
 * @param asked - What the block knows of the request.
 * @param page - The page of the texts.
 * @param checkingKey - The key of the checking text.
 * @returns The props of the form message.
 */
export const useAskedMessage = (
  { failure, failedTimes, isAsking }: AskedRequest,
  page: AccountPage,
  checkingKey: CheckingKey,
): FormMessageProps => {
  const { t } = useTranslation("account");
  const problemProps = useProblemProps();
  const shown = failure === undefined || isAsking ? undefined : toRequestDisplayState(failure, "failed");
  const problem = shown === undefined ? undefined : toFormProblem(shown, page);

  return problem === undefined
    ? { status: { tone: "progress", text: t(checkingKey) } }
    : { problem: problemProps(problem, failedTimes) };
};

/**
 * Gives one row of the section its request and the one way it changes a way in.
 *
 * A change sends its call and then asks for the ways in again, and the row's request runs until that answer is
 * there, so the row keeps its look and its waiting button. After a refusal that says the ways in on the page are
 * old, the ways in are asked again too, and the row's message keeps the problem. Any other failure asks nothing.
 *
 * When the ways in cannot be read after the call, the row's message is removed: the failed state of the section
 * takes the place of the rows, and no result is written after "Try again". Focus goes to the heading of the section
 * after a change that went well, when the section fell to its failed state, and when the answer took the control
 * of the row away; after any other problem it stays where it was.
 *
 * @param way - The member of the ways in that tells which control the row shows.
 * @param section - The heading of the section and the mark of its one running change.
 * @returns The request of the row, and `change`, which starts nothing while a change of the section runs.
 */
const useWayChange = (way: keyof SignInMethodsResponseDto, { headingRef, isChangingRef }: SectionParts) => {
  const queryClient = useQueryClient();
  const request = useFormRequest("waysIn");

  const sendAndRead = async (send: () => Promise<unknown>): Promise<void> => {
    try {
      await send();
    } catch (error: unknown) {
      if (saysWaysInAreOld(error)) {
        await readAgain(queryClient);
      }
      throw error;
    }
    await readAgain(queryClient);
  };

  const finish = (outcome: FormRequestOutcome<void>, hadBefore: boolean | undefined): void => {
    const now = queryClient.getQueryState(waysInKey);
    const isUnread = now?.status === "error";
    if (isUnread) {
      request.clear();
    }
    if (isUnread || outcome.kind === "ok" || now?.data?.[way] !== hadBefore) {
      headingRef.current?.focus();
    }
  };

  const change = async (
    send: () => Promise<unknown>,
    successText: string,
  ): Promise<FormRequestOutcome<void> | undefined> => {
    if (isChangingRef.current) {
      return undefined;
    }
    isChangingRef.current = true;
    const hadBefore = queryClient.getQueryData(waysInKey)?.[way];
    try {
      const outcome = await request.send(() => sendAndRead(send), successText);
      if (outcome !== undefined) {
        finish(outcome, hadBefore);
      }
      return outcome;
    } finally {
      isChangingRef.current = false;
    }
  };

  return { request, change };
};

/**
 * Gives the Password row its message and its two changes: "Add a password" sends the typed password, and "Remove
 * password" sends a call with no body. Each writes its result text when the change went well and the ways in were
 * read again. The password is passed on to the call and kept nowhere.
 *
 * @param section - The heading of the section and the mark of its one running change.
 * @returns Whether a change of the row runs, and what the row gets.
 */
const usePasswordWayIn = (section: SectionParts) => {
  const { t } = useTranslation("account");
  const { mutateAsync: sendPassword } = useSetPassword();
  const { mutateAsync: sendRemoval } = useRemovePassword();
  const { request, change } = useWayChange("hasPassword", section);

  const row: PasswordWayIn = {
    message: request.message,
    add: (newPassword) => change(() => sendPassword({ data: { newPassword } }), t("waysIn.passwordAdded")),
    remove: () => {
      void change(() => sendRemoval(), t("waysIn.passwordRemoved"));
    },
    clearMessage: request.clear,
  };

  return { isChanging: request.isSending, row };
};

/**
 * The state of the section "Ways to sign in": the ways in of the signed-in account, the one running request of the
 * section, the message of each row, and the focus move after a change.
 *
 * The ways in are a query of their own. It is asked when the section is put on the page, once also when the
 * development build mounts the section twice, and again after every change; never when the window gets focus.
 * While a request for them failed, `ways` is empty and the section shows its failed state with "Try again"; when
 * that gives an answer, focus goes to the heading, because the button has left. A second press before the page
 * has shown that the request runs joins that request and sends no other.
 *
 * The section sends one request at a time: while the ways in are asked or a change runs, `isBusy` is set, and a
 * row starts nothing. A `401` of any of its requests gets no message of its own: the app's rule for a lost session
 * asks the session again and moves a signed-out user to the sign-in page.
 *
 * @returns The ways in, what the status block knows, whether the section is busy, the ref of the heading, "Try
 * again", and what the Password row gets.
 */
export const useWaysIn = (): WaysIn => {
  const { data, error, errorUpdateCount, isFetching, refetch } = useQuery(signInMethodsQueryOptions());
  const failure = useKeptFailure(error, isFetching);
  const headingRef = useRef<HTMLHeadingElement>(null);
  const isChangingRef = useRef(false);
  const password = usePasswordWayIn({ headingRef, isChangingRef });

  const tryAgain = (): void => {
    if (isFetching) {
      return;
    }
    void refetch({ cancelRefetch: false }).then((answer) => {
      if (!answer.isError) {
        headingRef.current?.focus();
      }
    });
  };

  return {
    ways: failure === undefined ? data : undefined,
    asked: { failure, failedTimes: errorUpdateCount, isAsking: isFetching },
    isBusy: isFetching || password.isChanging,
    headingRef,
    tryAgain,
    password: password.row,
    google: { message: {}, connect: () => undefined, disconnect: () => undefined },
  };
};
