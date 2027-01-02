import { QueryClientProvider } from "@tanstack/react-query";
import type { PropsWithChildren } from "react";
import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import { renderHook } from "vitest-browser-react";
import {
  applyAccountMock,
  applyResumesMock,
  libraryQueryOptions,
  libraryReads,
  markSessionStale,
  mockEmptyLibrary,
  mockFilledLibrary,
  mockResumes,
  releaseHeldLibraryRequests,
  releaseHeldResumeRequests,
  resumeChangesOf,
  resumeQueryOptions,
  resumeReads,
  sentLibraryRequests,
  sentResumeRequests,
  sessionQueryOptions,
  signInMethodsQueryOptions,
  applyLibraryMock,
  useCreateResume,
  useDeleteResume,
  userDataKey,
  useRenameResume,
} from "@/api";
import type { LibraryMockAnswer, ResumeOperationName } from "@/api";
import { waitForArrival } from "@/shared/testing";
import { openAppAt } from "./app-harness";
import { queryClient } from "./query-client";
import { router } from "./router";

/**
 * The first person of this browser is Lin, whose library is empty, so its page shows {@link emptyText}. The second is
 * Ada, whose library is filled, so its page does not.
 */
const lin = { session: "signed-in-as-another" } as const;

const ada = { session: "signed-in" } as const;

const linAddress = "lin@example.test";

const adaAddress = "ada@example.test";

const emptyText = "No jobs yet. Add a job with its first role, and then the bullets that say what you did.";

const libraryOfLin = { ...mockEmptyLibrary, libraryId: "01980000-0000-7000-8000-0000000000ff" };

const libraryKey = libraryQueryOptions().queryKey;

const sessionKey = sessionQueryOptions().queryKey;

const header = page.getByRole("banner");

const main = page.getByRole("main");

const workHeading = main.getByRole("heading", { level: 2, name: "Work experience", exact: true });

const emptyWork = main.getByText(emptyText, { exact: true });

const titleOf = (name: string) => main.getByRole("heading", { name, exact: true, level: 1 });

/**
 * Lists the keys of every cached answer that holds data of a user.
 *
 * @returns The keys.
 */
const userDataInCache = () =>
  queryClient
    .getQueryCache()
    .findAll({ queryKey: userDataKey })
    .map(({ queryKey }) => queryKey);

/**
 * Puts an answer with data of the present user into the cache that no part of the page reads. The library leaves the
 * cache with its page, so only an answer that outlives its page shows whether the rule dropped it.
 */
const keepAnAnswer = (): void => {
  queryClient.setQueryData([...userDataKey, "an answer that outlives its page"], "private to Lin");
};

/**
 * Opens the library page as Lin, waits for her library, and leaves one more answer with her data in the cache.
 *
 * @returns A promise that settles when the library is on the page.
 */
const openLibraryOfLin = async (): Promise<void> => {
  await applyAccountMock(lin);
  await applyLibraryMock({ library: libraryOfLin });
  await openAppAt("/library");
  await expect.element(emptyWork).toBeVisible();
  keepAnAnswer();
};

/**
 * Opens the library page as Lin with a request for her library that stays open.
 *
 * @returns A promise that settles when the server took the request.
 */
const openHeldLibraryOfLin = async (): Promise<void> => {
  await applyAccountMock(lin);
  await applyLibraryMock({ library: { late: libraryOfLin } });
  await openAppAt("/library");
  await expect.poll(libraryReads).toBe(1);
};

/**
 * Makes the server know Ada as the user of this browser, as a sign-in in another tab does, and lets the open page ask
 * for the session again.
 *
 * @param library - What the route of the library answers her.
 * @returns A promise that settles when the page has the new session answer.
 */
const changeToAda = async (library: LibraryMockAnswer): Promise<void> => {
  await applyAccountMock(ada);
  await applyLibraryMock({ library });
  await markSessionStale(queryClient);
  expect(queryClient.getQueryData(sessionKey)?.email).toBe(adaAddress);
};

/**
 * Signs Ada in with the form of the sign-in page that is open.
 *
 * @returns A promise that settles when the form was submitted.
 */
const signInAsAda = async (): Promise<void> => {
  await main.getByRole("textbox", { name: "E-mail address" }).fill(adaAddress);
  await main.getByLabelText("Password", { exact: true }).fill("the password of Ada");
  await main.getByRole("button", { name: "Sign in", exact: true }).click();
};

/**
 * Signs Lin out with the button of the header, signs Ada in and opens her library.
 *
 * @returns A promise that settles when the page of her library is open.
 */
const signOutAndInAsAda = async (): Promise<void> => {
  await header.getByRole("button", { name: "Sign out", exact: true }).click();
  await expect.element(titleOf("Sign in")).toBeVisible();
  await applyLibraryMock({ library: mockFilledLibrary });
  await signInAsAda();
  await header.getByRole("link", { name: "Library", exact: true }).click();
  await expect.element(titleOf("Your library")).toBeVisible();
};

/**
 * Waits until the page has asked for the library of the second user, then answers the request of the first one, and
 * gives that late answer time to arrive. The second user has to have a request of her own: one that joined the open
 * request of the first would get her answer.
 *
 * @returns A promise that settles after both waits.
 */
const answerLinLate = async (): Promise<void> => {
  await expect.poll(libraryReads).toBe(2);
  releaseHeldLibraryRequests();
  await waitForArrival();

  expect(libraryReads()).toBe(2);
};

/**
 * Expects the library of Ada on the page and in the cache, and nothing of the one of Lin.
 *
 * @returns A promise that settles when the page was read.
 */
const expectLibraryOfAda = async (): Promise<void> => {
  await expect.element(workHeading).toBeVisible();
  expect(emptyWork.elements()).toHaveLength(0);
  expect(queryClient.getQueryData(libraryKey)).toEqual(mockFilledLibrary);
};

test("drops the library when the user signs out, and asks for nothing again by itself", async () => {
  await openLibraryOfLin();

  await header.getByRole("button", { name: "Sign out", exact: true }).click();

  await expect.element(titleOf("Sign in")).toBeVisible();
  expect(userDataInCache()).toEqual([]);
  await waitForArrival();
  expect(libraryReads()).toBe(1);
});

test("drops the library when a request answers that the session is gone", async () => {
  await openLibraryOfLin();
  await applyAccountMock({ session: "signed-out", calls: { setLanguage: "NotSignedIn" } });

  await header.getByRole("combobox").selectOptions("es");

  await expect.element(titleOf("Iniciar sesión")).toBeVisible();
  expect(userDataInCache()).toEqual([]);
});

test("drops the library when the session ended in another tab and the page asks again", async () => {
  await openLibraryOfLin();
  await page.getByRole("contentinfo").getByRole("link", { name: "Terms of Service", exact: true }).click();
  await expect.element(titleOf("Terms of Service")).toBeVisible();
  await applyAccountMock({ session: "signed-out" });

  await header.getByRole("link", { name: "Library", exact: true }).click();

  await expect.element(titleOf("Sign in")).toBeVisible();
  expect(userDataInCache()).toEqual([]);
});

test("drops the library when the session answer names another account", async () => {
  await openLibraryOfLin();

  await changeToAda({ late: mockFilledLibrary });

  expect(queryClient.getQueryData(libraryKey)).toBeUndefined();
  expect(userDataInCache().flat()).not.toContain("an answer that outlives its page");
  await expect.poll(libraryReads).toBe(2);
});

test("shows nothing of the first library after another account is named, and then the second one", async () => {
  await openLibraryOfLin();
  const firstTitle = titleOf("Your library").element();

  await changeToAda({ late: mockFilledLibrary });

  await expect.element(emptyWork).not.toBeInTheDocument();
  await expect.element(titleOf("Your library")).toHaveFocus();
  expect(workHeading.elements()).toHaveLength(0);
  expect(firstTitle.isConnected).toBe(false);

  await expect.poll(libraryReads).toBe(2);
  releaseHeldLibraryRequests();

  await expectLibraryOfAda();
});

test("the late answer to the first user is neither shown nor stored on a page that stayed open", async () => {
  await openHeldLibraryOfLin();

  await changeToAda(mockFilledLibrary);
  await answerLinLate();

  await expectLibraryOfAda();
});

test("the late answer to the first user does not reach the one who signed in after the sign-out", async () => {
  await openHeldLibraryOfLin();
  await signOutAndInAsAda();

  await answerLinLate();

  await expectLibraryOfAda();
});

test("the late answer to a save of the first user changes nothing for the one who signed in next", async () => {
  await openLibraryOfLin();
  await applyLibraryMock({ calls: { saveProfile: "loading" } });
  await main.getByRole("button", { name: "Add your profile", exact: true }).click();
  await main.getByRole("textbox", { name: "Full name", exact: true }).fill("Lin Example");
  await main.getByRole("button", { name: "Save", exact: true }).click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await signOutAndInAsAda();
  await expectLibraryOfAda();
  const shown: unknown[] = [];
  onTestFinished(
    queryClient.getQueryCache().subscribe(() => {
      shown.push(queryClient.getQueryData(libraryKey));
    }),
  );

  releaseHeldLibraryRequests();

  await expect.poll(() => queryClient.getMutationCache().getAll()).toEqual([]);
  await waitForArrival();
  await expectLibraryOfAda();
  expect(shown).toEqual(shown.map(() => mockFilledLibrary));
  expect(
    main
      .getByRole("status")
      .elements()
      .map((element) => element.textContent),
  ).toEqual([""]);
});

test("a visitor who opens the library signs in and comes back to it, and no library is asked before", async () => {
  await applyLibraryMock({ library: mockFilledLibrary });
  await openAppAt("/library");
  await expect.element(titleOf("Sign in")).toBeVisible();
  expect(router.state.location.href).toBe("/sign-in?returnTo=%2Flibrary");
  await waitForArrival();
  expect(libraryReads()).toBe(0);

  await signInAsAda();

  await expect.element(titleOf("Your library")).toBeVisible();
  await expectLibraryOfAda();
  expect(router.state.location.href).toBe("/library");
  expect(libraryReads()).toBe(1);
});

test("the page of the ways to sign in shows nothing of the first account after another one is named", async () => {
  const changed = "Google is disconnected. From now on, sign in with your password. Your other devices are signed out.";
  await applyAccountMock({ ...lin, waysIn: "both" });
  await openAppAt("/account");
  await expect.element(main.getByText(linAddress, { exact: true })).toBeVisible();
  await main.getByRole("button", { name: "Disconnect Google", exact: true }).click();
  await expect.element(main.getByText(changed, { exact: true })).toBeVisible();

  await applyAccountMock({ ...ada, waysIn: "password-only" });
  await markSessionStale(queryClient);

  await expect.element(main.getByText(adaAddress, { exact: true })).toBeVisible();
  await expect.element(main.getByRole("button", { name: "Connect Google", exact: true })).toBeVisible();
  expect(main.getByText(changed, { exact: true }).elements()).toHaveLength(0);
  expect(main.getByText(linAddress).elements()).toHaveLength(0);
});

test.for([
  {
    when: "the same account is named again",
    change: async () => {
      await applyAccountMock(lin);
      await markSessionStale(queryClient);
    },
  },
  {
    when: "the session request fails",
    change: async () => {
      await applyAccountMock({ session: "failed" });
      await markSessionStale(queryClient);
    },
  },
  {
    when: "the language of the account changes",
    change: () => {
      queryClient.setQueryData(sessionKey, { state: "SignedIn", email: linAddress, language: "es" });
      return Promise.resolve();
    },
  },
])("keeps the library and its page when $when", async ({ change }) => {
  await openLibraryOfLin();
  const title = titleOf("Your library").element();

  await change();
  await waitForArrival();

  expect(userDataInCache()).toHaveLength(2);
  expect(queryClient.getQueryData(libraryKey)).toEqual(libraryOfLin);
  expect(title.isConnected).toBe(true);
  expect(document.activeElement).not.toBe(title);
  expect(libraryReads()).toBe(1);
});

test("a page the browser kept is the page of the second user when another one signed in in the meantime", async () => {
  await openLibraryOfLin();
  const firstTitle = titleOf("Your library").element();
  await applyAccountMock(ada);
  await applyLibraryMock({ library: mockFilledLibrary });

  window.dispatchEvent(new PageTransitionEvent("pageshow", { persisted: true }));

  await expect.element(emptyWork).not.toBeInTheDocument();
  await expectLibraryOfAda();
  expect(firstTitle.isConnected).toBe(false);
});

test("drops the ways to sign in with the library", async () => {
  await applyAccountMock({ ...lin, waysIn: "google-only" });
  await openAppAt("/account");
  await expect.element(main.getByRole("button", { name: "Disconnect Google", exact: true })).toBeVisible();
  keepAnAnswer();

  await applyAccountMock({ ...ada, waysIn: "loading" });
  await markSessionStale(queryClient);

  expect(queryClient.getQueryData(signInMethodsQueryOptions().queryKey)).toBeUndefined();
  await expect.element(main.getByText("Checking your ways to sign in…", { exact: true })).toBeVisible();
  expect(userDataInCache().flat()).not.toContain("an answer that outlives its page");
});

const resumeOfLin = { ...mockResumes[1], name: "Resume of Lin" };

const resumeOfAda = { ...mockResumes[1], name: "Resume of Ada" };

const newNameOfLin = "New name of Lin";

const tick = { kind: "shown", isShown: true, itemIds: [mockFilledLibrary.contacts[0]?.id ?? ""] } as const;

const queue = resumeChangesOf(queryClient);

/**
 * Opens the page of the resumes as Lin, who has one, with a route that holds its answers.
 *
 * @param held - The route.
 * @returns A promise that settles when the page is there and her resume is in the cache.
 */
const openResumesOfLin = async (held: ResumeOperationName): Promise<void> => {
  await applyAccountMock(lin);
  await applyLibraryMock({ library: mockFilledLibrary });
  await applyResumesMock({ resumes: [resumeOfLin], calls: { [held]: "loading" } });
  await openAppAt("/resumes");
  await expect.element(titleOf("Your resumes")).toBeVisible();
  await expect.poll(() => queryClient.getQueryData(sessionKey)?.email).toBe(linAddress);
  await queryClient.query(resumeQueryOptions(resumeOfLin.id));
};

/**
 * Signs Lin out with the button of the header, and waits for the sign-in page.
 *
 * @returns A promise that settles when it is there.
 */
const signOutLin = async (): Promise<void> => {
  await header.getByRole("button", { name: "Sign out", exact: true }).click();
  await expect.element(titleOf("Sign in")).toBeVisible();
};

/**
 * Lets the held answers go, gives them time to arrive, and expects that nothing of Lin came back into the cache.
 *
 * @returns A promise that settles after the wait.
 */
const expectNothingOfLinLate = async (): Promise<void> => {
  releaseHeldResumeRequests();
  await waitForArrival();

  const answers = queryClient.getQueryCache().getAll();
  expect(JSON.stringify(answers.map(({ state }) => state.data))).not.toMatch(/(?:Resume|New name) of Lin/u);
};

test.for([
  {
    how: "another account is named",
    change: () => changeToAda(mockFilledLibrary),
  },
  {
    how: "the user signs out and another one signs in",
    change: async () => {
      await signOutLin();
      await signInAsAda();
      await expect.element(header.getByRole("button", { name: "Sign out", exact: true })).toBeVisible();
    },
  },
])("the changes that wait leave with their user when $how", async ({ change }) => {
  onTestFinished(queue.dropAll);
  await openResumesOfLin("showResumeItems");
  queue.press(resumeOfLin.id, [tick, tick, tick]);
  await expect.poll(sentResumeRequests).toHaveLength(1);
  await applyResumesMock({ resumes: [resumeOfAda], calls: { showResumeItems: "ok" } });

  await change();
  const unsaved = queue.hasUnsaved();
  await expectNothingOfLinLate();

  expect([unsaved, sentResumeRequests().length]).toEqual([false, 1]);
  queue.press(resumeOfAda.id, [tick]);
  await expect.poll(queue.hasUnsaved).toBe(false);
  await waitForArrival();
  expect(sentResumeRequests()).toHaveLength(2);
  expect(queryClient.getQueryData(resumeQueryOptions(resumeOfAda.id).queryKey)?.name).toBe("Resume of Ada");
});

const { id: resumeId, version } = resumeOfLin;

/**
 * Gives the three calls of the resumes as functions without an argument, each for the resume of Lin.
 */
const useCallsOfLin = () => {
  const create = useCreateResume();
  const rename = useRenameResume();
  const remove = useDeleteResume();
  return {
    createResume: () => create({ data: { libraryId: mockFilledLibrary.libraryId, name: newNameOfLin } }),
    renameResume: () => rename({ resumeId, data: { version, name: newNameOfLin } }),
    deleteResume: () => remove({ resumeId, params: { version } }),
  };
};

test.for(["createResume", "renameResume", "deleteResume"] as const)(
  "a held %s that is answered after the sign-out leaves nothing behind",
  async (name) => {
    await openResumesOfLin(name);
    const wrapper = (props: PropsWithChildren) => <QueryClientProvider client={queryClient} {...props} />;
    const { result, unmount } = await renderHook(useCallsOfLin, { wrapper });
    const end = result.current[name]();
    await expect.poll(sentResumeRequests).toHaveLength(1);

    await signOutLin();
    await unmount();
    const readsBefore = resumeReads();
    await expectNothingOfLinLate();

    await expect(end).resolves.toEqual({ kind: "dropped" });
    expect(queryClient.getMutationCache().getAll()).toEqual([]);
    expect(resumeReads()).toEqual(readsBefore);
  },
);
