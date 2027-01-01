import { useQuery, useQueryClient } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import { useEffect, useEffectEvent, useRef, useState } from "react";
import type { RefObject } from "react";
import {
  askSignInMethodsAgain,
  signInMethodsQueryOptions,
  toRequestDisplayState,
  useGoogleUnlink,
  useRemovePassword,
  useSetPassword,
} from "@/api";
import type { LeaveForProvider, ProblemCode, SignInMethodsResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { toFormProblem } from "./form-texts";
import type { AccountPage } from "./form-texts";
import { useGoogleTrip } from "./google-block";
import { afterNextPaint, useNoticeMessage } from "./google-notice";
import { readGoogleResult } from "./google-result";
import type { GoogleResultCode } from "./google-result";
import { useFormRequest, useProblemProps } from "./use-form-request";
import type { FormRequestOutcome, ProgressKey } from "./use-form-request";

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
 * The result of a trip to Google in the address of the account page, as the section gets it.
 */
export interface GoogleTripResult {
  /** The `google` value of the address of the page, as it is; nothing when the address holds none. */
  readonly value?: string | undefined;

  /** Called when the section has read a value, so the page takes the value out of its address. */
  readonly onRead?: (() => void) | undefined;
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

  /** Whether a request of the section runs: the one for the ways in, a change of a row, or the start of a trip. */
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
const oldWaysInCodes: readonly ProblemCode[] = ["LastSignInMethod", "PasswordAlreadySet", "GoogleAlreadyConnected"];

const isEmpty = ({ status, problem }: FormMessageProps): boolean => status === undefined && problem === undefined;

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
 * Gives one row of the section a request and the two ways it is used: a change of a way in, and the start of a
 * trip that changes nothing by itself.
 *
 * A change sends its call and then asks for the ways in again, and the row's request runs until that answer is
 * there, so the row keeps its look and its waiting button. A trip sends its call and asks nothing after it: it
 * ends when the page is shown again, with nothing changed. After a refusal of either that says the ways in on the
 * page are old, the ways in are asked again, and the row's message keeps the problem. Any other failure asks
 * nothing.
 *
 * When the ways in cannot be read after the call, the row's message is removed: the failed state of the section
 * takes the place of the rows, and no result is written after "Try again". Focus goes to the heading of the section
 * after a change that went well, when the section fell to its failed state, and when the answer took the control
 * of the row away; after any other problem, and after a trip that ended, it stays where it was.
 *
 * @param way - The member of the ways in that tells which control the row shows.
 * @param section - The heading of the section and the mark of its one running change.
 * @param progressKey - The key of the text shown while the request runs; the sending text when absent.
 * @returns The request of the row, and `change` and `leave`, which start nothing while a request of a row runs.
 */
const useWayChange = (
  way: keyof SignInMethodsResponseDto,
  { headingRef, isChangingRef }: SectionParts,
  progressKey?: ProgressKey,
) => {
  const queryClient = useQueryClient();
  const request = useFormRequest("waysIn", progressKey);

  const readWhenOld = async (send: () => Promise<unknown>): Promise<void> => {
    try {
      await send();
    } catch (error: unknown) {
      if (saysWaysInAreOld(error)) {
        await readAgain(queryClient);
      }
      throw error;
    }
  };

  const sendAndRead = async (send: () => Promise<unknown>): Promise<void> => {
    await readWhenOld(send);
    await readAgain(queryClient);
  };

  const finish = (hasChanged: boolean, hadBefore: boolean | undefined): void => {
    const now = queryClient.getQueryState(waysInKey);
    const isUnread = now?.status === "error";
    if (isUnread) {
      request.clear();
    }
    if (isUnread || hasChanged || now?.data?.[way] !== hadBefore) {
      headingRef.current?.focus();
    }
  };

  const run = async (
    call: () => Promise<void>,
    successText: string | undefined,
    isChange: boolean,
  ): Promise<FormRequestOutcome<void> | undefined> => {
    if (isChangingRef.current) {
      return undefined;
    }
    isChangingRef.current = true;
    const hadBefore = queryClient.getQueryData(waysInKey)?.[way];
    try {
      const outcome = await request.send(call, successText);
      if (outcome !== undefined) {
        finish(isChange && outcome.kind === "ok", hadBefore);
      }
      return outcome;
    } finally {
      isChangingRef.current = false;
    }
  };

  return {
    request,
    change: (send: () => Promise<unknown>, successText: string) => run(() => sendAndRead(send), successText, true),
    leave: (trip: () => Promise<unknown>) => run(() => readWhenOld(trip), undefined, false),
  };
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
 * Reads the result of a trip to Google that connects a Google account, from the `google` value of the address of
 * the account page, and builds the text of it for the message of the Google row.
 *
 * The value is held until the rows are on the page: while the ways in are checked, and while the section shows its
 * failed state, nothing is read, so the value stays in the address. Once the rows show, the hook waits until the
 * browser has painted them and writes the code then. So the status element of the row is on the page before its
 * text, and an alert is a new element, which is what a screen reader announces. A section that is mounted twice,
 * as the development build mounts it, gives up the first wait and writes once.
 *
 * The value is only compared with the fixed codes of the account page and never rendered: every text comes from
 * the `account` translation files by the key of the code. The code `connected` is written only when the ways in
 * on the page hold a Google account, so an address alone never makes the page say that Google is connected. Every
 * value that was read, a code or not, written or not, is reported through `onRead` once, so the page removes it
 * from its address. Without a value nothing is read and nothing is reported.
 *
 * @param result - The value of the address and the callback.
 * @param ways - The ways in the rows show; nothing while the section shows no rows.
 * @returns The message of the written result, empty before one was written, and `clear`, which removes it.
 */
const useTripResult = ({ value, onRead }: GoogleTripResult, ways: SignInMethodsResponseDto | undefined) => {
  const [written, setWritten] = useState<GoogleResultCode>();
  const message = useNoticeMessage(written);
  const areRowsShown = ways !== undefined;

  const read = useEffectEvent((raw: string) => {
    const code = readGoogleResult(raw, "account");
    if (code !== undefined && (code !== "connected" || ways?.hasGoogle === true)) {
      setWritten(code);
    }
    onRead?.();
  });

  useEffect(() => {
    if (value === undefined || !areRowsShown) {
      return undefined;
    }
    return afterNextPaint(() => {
      read(value);
    });
  }, [value, areRowsShown]);

  const clear = (): void => {
    setWritten(undefined);
  };

  return { message, clear };
};

/**
 * Gives the Google row its message and its two actions.
 *
 * "Connect Google" starts the same trip as "Continue with Google", with the purpose "connect" and no return
 * address: the start request, and then the move to the address the server answered, through the function the row
 * passes. While the request runs the message holds "Opening Google…", and the waiting look stays until the page is
 * gone; when the browser shows the page again from its history, the row is at rest. The result of the trip comes
 * back in the address of the account page. When the server answers that a Google account is connected already, the
 * ways in are asked again.
 *
 * "Disconnect Google" sends a call with no body, with no confirmation, and writes its result text when the change
 * went well and the ways in were read again.
 *
 * The row has one message for both actions and for the result of a trip that came back in the address: the action
 * that starts removes what the other one left and the text of that result, and while neither action has a message
 * the row shows the result.
 *
 * @param section - The heading of the section and the mark of its one running change.
 * @param result - The message of the result of a trip, and the function that removes it.
 * @returns Whether a request of the row runs, and what the row gets.
 */
const useGoogleWayIn = (section: SectionParts, result: ReturnType<typeof useTripResult>) => {
  const { t } = useTranslation("account");
  const trip = useGoogleTrip();
  const { mutateAsync: sendUnlink } = useGoogleUnlink();
  const connecting = useWayChange("hasGoogle", section, "google.opening");
  const disconnecting = useWayChange("hasGoogle", section);

  const ownMessage = [connecting.request.message, disconnecting.request.message].find((message) => !isEmpty(message));

  const row: GoogleWayIn = {
    message: ownMessage ?? result.message,
    connect: (leaveForProvider) => {
      void connecting.leave(() => {
        disconnecting.request.clear();
        result.clear();
        return trip({ purpose: "Connect" }, leaveForProvider);
      });
    },
    disconnect: () => {
      void disconnecting.change(() => {
        connecting.request.clear();
        result.clear();
        return sendUnlink();
      }, t("waysIn.googleDisconnected"));
    },
  };

  return { isChanging: connecting.request.isSending || disconnecting.request.isSending, row };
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
 * The section sends one request at a time: while the ways in are asked, a change runs or a trip to Google starts,
 * `isBusy` is set, and a row starts nothing. A `401` of any of its requests gets no message of its own: the app's
 * rule for a lost session asks the session again and moves a signed-out user to the sign-in page.
 *
 * The section also gets the result of a trip to Google that the address of the account page holds, and shows its
 * text in the message of the Google row once the rows are on the page.
 *
 * @param result - The `google` value of the address of the page and the callback for a value that was read; none
 *   when absent.
 * @returns The ways in, what the status block knows, whether the section is busy, the ref of the heading, "Try
 * again", and what the Password row and the Google row get.
 */
export const useWaysIn = (result: GoogleTripResult = {}): WaysIn => {
  const { data, error, errorUpdateCount, isFetching, refetch } = useQuery(signInMethodsQueryOptions());
  const failure = useKeptFailure(error, isFetching);
  const headingRef = useRef<HTMLHeadingElement>(null);
  const isChangingRef = useRef(false);
  const password = usePasswordWayIn({ headingRef, isChangingRef });
  const ways = failure === undefined ? data : undefined;
  const google = useGoogleWayIn({ headingRef, isChangingRef }, useTripResult(result, ways));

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
    ways,
    asked: { failure, failedTimes: errorUpdateCount, isAsking: isFetching },
    isBusy: isFetching || password.isChanging || google.isChanging,
    headingRef,
    tryAgain,
    password: password.row,
    google: google.row,
  };
};
