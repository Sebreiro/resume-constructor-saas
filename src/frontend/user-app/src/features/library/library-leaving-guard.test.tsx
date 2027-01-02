import { MutationCache, QueryClient, QueryClientProvider, useQuery } from "@tanstack/react-query";
import {
  Link,
  Navigate,
  Outlet,
  createBrowserHistory,
  createRootRoute,
  createRoute,
  createRouter,
  RouterProvider,
} from "@tanstack/react-router";
import { expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import {
  applyAccountMock,
  applyLibraryMock,
  isSessionLostError,
  libraryReads,
  markSessionStale,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
  sessionQueryOptions,
  useSignOut,
} from "@/api";
import type { LibraryCallAnswer } from "@/api";
import { I18nProvider } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { LibraryScreen } from "./library-screen";

const finishFirst = "This text is not saved yet. Save it or press Cancel first.";

const failedText = "The server failed to answer. Try again.";

const nameField = page.getByLabelText("Full name", { exact: true });

const save = page.getByRole("button", { name: "Save", exact: true });

const alert = page.getByRole("alert");

const accountLink = page.getByRole("link", { name: "Account", exact: true });

const signOut = page.getByRole("button", { name: "Sign out", exact: true });

const signInPage = page.getByText("The sign-in page", { exact: true });

const accountPage = page.getByText("The account page", { exact: true });

/**
 * A header as the app has it: a link to another page and "Sign out".
 */
const TestShell = () => {
  const { mutate } = useSignOut();

  return (
    <>
      <Link to="/account">Account</Link>
      <button
        type="button"
        onClick={() => {
          mutate(undefined);
        }}
      >
        Sign out
      </button>
      <Outlet />
    </>
  );
};

/**
 * The library page behind a guard as the app has it: a signed-out answer moves to the sign-in page, and each account
 * gets a page of its own.
 */
const GuardedLibrary = () => {
  const { data: session } = useQuery(sessionQueryOptions());
  const returnTo = { returnTo: "/library" };

  return session?.state === "SignedOut" ? (
    <Navigate to="/sign-in" search={returnTo} replace />
  ) : (
    <LibraryScreen key={session?.email} />
  );
};

/**
 * Builds the router of the test on the history of the browser, with the account page as the entry before the library.
 * The history of a memory router does not ask before "Back", so it cannot stand in here. After the test the address
 * of the test page is back.
 */
const startRouter = () => {
  const address = window.location.href;
  window.history.pushState(null, "", "/account");
  const history = createBrowserHistory();
  const rootRoute = createRootRoute({ component: TestShell });
  const routeOf = (path: string, component: () => React.ReactNode) =>
    createRoute({ getParentRoute: () => rootRoute, path, component });
  const routeTree = rootRoute.addChildren([
    routeOf("/library", GuardedLibrary),
    routeOf("/account", () => <p>The account page</p>),
    routeOf("/sign-in", () => <p>The sign-in page</p>),
  ]);
  onTestFinished(() => {
    history.destroy();
    window.history.replaceState(null, "", address);
  });

  return createRouter({ routeTree, history });
};

/**
 * Renders the library page with a stored profile, opens the form of the profile and types another name.
 *
 * @param typed - The name that is typed; the form stays unchanged when absent.
 * @param answer - What the save answers.
 * @returns The router and the query client.
 */
const renderForm = async (typed?: string, answer: LibraryCallAnswer = "ok") => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary, calls: { saveProfile: answer } });
  const router = startRouter();
  const queryClient: QueryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
    mutationCache: new MutationCache({
      onError: (error) => {
        if (isSessionLostError(error)) {
          void markSessionStale(queryClient);
        }
      },
    }),
  });
  await render(
    <I18nProvider>
      <QueryClientProvider client={queryClient}>
        <RouterProvider router={router} />
      </QueryClientProvider>
    </I18nProvider>,
  );
  await expect.element(accountPage).toBeVisible();
  await router.navigate({ to: "/library" });
  await page.getByRole("button", { name: "Edit Profile", exact: true }).click();
  await expect.element(nameField).toHaveFocus();
  if (typed !== undefined) {
    await nameField.fill(typed);
  }

  return { router, queryClient };
};

/**
 * Holds every request for the session from now on.
 *
 * @returns The function that lets them go on, and then answers them with the given answer when there is one.
 */
const holdSession = () => {
  let release: (answer: Response | undefined) => void = () => undefined;
  const promise = new Promise<Response | undefined>((resolve) => {
    release = resolve;
  });
  const fetchNow = globalThis.fetch;
  const held = vi.spyOn(globalThis, "fetch").mockImplementation(async (input, init) => {
    const isSession = input instanceof Request && input.url.endsWith("/api/account/session");
    return (isSession ? await promise : undefined) ?? fetchNow(input, init);
  });
  onTestFinished(() => {
    release(undefined);
    held.mockRestore();
  });

  return { release };
};

/**
 * Saves a typed name with a session the server no longer knows, while the answer about the session is held.
 *
 * @returns The function that lets the session answer.
 */
const saveWithLostSession = async () => {
  await renderForm("Ada Lovelace", "NotSignedIn");
  const held = holdSession();
  await save.click();
  await expect.poll(() => sentLibraryRequests().length).toBe(1);

  return held;
};

const asksBeforeUnload = (): boolean => {
  const unload = new Event("beforeunload", { cancelable: true });
  window.dispatchEvent(unload);
  return unload.defaultPrevented;
};

const expectHeld = async (): Promise<void> => {
  await expect.element(alert).toHaveTextContent(finishFirst);
  await expect.element(save).toHaveFocus();
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  await expect.element(accountPage).not.toBeInTheDocument();
  await expect.poll(() => window.location.pathname).toBe("/library");
};

test("holds a link of the header and Back while the form is changed, and lets both pass when it is not", async () => {
  await renderForm("Ada Lovelace");

  await accountLink.click();
  await expectHeld();
  const firstAlert = alert.element();
  await nameField.click();
  window.history.back();
  await expect.poll(() => alert.element() === firstAlert).toBe(false);
  await expectHeld();

  await nameField.fill("Ada Pérez");
  window.history.back();
  await expect.element(accountPage).toBeVisible();
  window.history.forward();
  await page.getByRole("button", { name: "Edit Profile", exact: true }).click();
  await accountLink.click();
  await expect.element(accountPage).toBeVisible();
  await expect.element(alert).not.toBeInTheDocument();
});

test("holds no move inside the page while the form is changed, and still holds the way out", async () => {
  await renderForm("Ada Lovelace");
  const linkTo = (name: string) => page.getByRole("link", { name, exact: true });
  const hashNow = () => window.location.hash;

  await linkTo("Work experience").click();
  await expect.poll(hashNow).toBe("#experience");
  await linkTo("Profile").click();
  await expect.poll(hashNow).toBe("#profile");
  window.history.back();
  await expect.poll(hashNow).toBe("#experience");
  window.history.back();
  await expect.poll(hashNow).toBe("");
  window.history.forward();
  await expect.poll(hashNow).toBe("#experience");
  await waitForArrival();

  await expect.element(alert).not.toBeInTheDocument();
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  await expect.element(page.getByRole("heading", { name: "Profile", exact: true })).toHaveFocus();
  expect(asksBeforeUnload()).toBe(true);
  await accountLink.click();
  await expectHeld();
});

test("a section typed into the address counts as a press on its link, and 'Back' moves no focus", async () => {
  await renderForm("Ada Lovelace");

  window.location.hash = "experience";

  const work = page.getByRole("heading", { name: "Work experience", exact: true });
  await expect.element(work).toHaveFocus();
  await page.getByRole("link", { name: "Profile", exact: true }).click();
  await page.getByRole("link", { name: "Work experience", exact: true }).click();
  await nameField.click();
  window.history.back();
  await expect.poll(() => window.location.hash).toBe("#profile");
  await waitForArrival();
  await expect.element(nameField).toHaveFocus();
  await expect.element(alert).not.toBeInTheDocument();
});

test("holds a link while the save of a changed form runs, and keeps the progress text", async () => {
  await renderForm("Ada Lovelace", "loading");
  await save.click();
  await expect.element(page.getByText("Saving…", { exact: true })).toBeVisible();
  await expect.poll(sentLibraryRequests).toHaveLength(1);

  await accountLink.click();
  await waitForArrival();

  await expect.element(nameField).toHaveValue("Ada Lovelace");
  await expect.element(page.getByText("Saving…", { exact: true })).toBeVisible();
  await expect.element(save).toHaveFocus();
  await expect.element(alert).not.toBeInTheDocument();
  releaseHeldLibraryRequests();
  await expect.element(page.getByRole("form")).not.toBeInTheDocument();
  await accountLink.click();
  await expect.element(accountPage).toBeVisible();
});

test("asks before an unload only while the form is changed", async () => {
  await renderForm();
  const whenOpened = asksBeforeUnload();

  await nameField.fill("Ada Lovelace");
  const whenChanged = asksBeforeUnload();
  await page.getByRole("button", { name: "Cancel", exact: true }).click();
  await expect.element(page.getByRole("form")).not.toBeInTheDocument();

  expect([whenOpened, whenChanged, asksBeforeUnload()]).toEqual([false, true, false]);
});

test("signs out with a changed form open, and holds nothing", async () => {
  const { router } = await renderForm("Ada Lovelace");

  await signOut.click();

  await expect.element(signInPage).toBeVisible();
  expect(router.state.location.search).toEqual({ returnTo: "/library" });
  expect(document.body.textContent).not.toContain("Ada");
  await expect.element(nameField).not.toBeInTheDocument();
  expect([asksBeforeUnload(), sentLibraryRequests()]).toEqual([false, []]);
});

test("keeps the form while the session is asked again, and goes to the sign-in page when it has ended", async () => {
  const { release } = await saveWithLostSession();
  await waitForArrival();
  await expect.element(page.getByText("Saving…", { exact: true })).toBeVisible();
  await expect.element(save).toHaveAttribute("aria-disabled", "true");
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  await applyAccountMock({ session: "signed-out" });
  release(undefined);

  await expect.element(signInPage).toBeVisible();
  await expect.element(nameField).not.toBeInTheDocument();
  expect(document.body.textContent).not.toContain("Ada");
});

test.for([
  { session: "names the same account", answer: undefined },
  { session: "cannot be read", answer: new Response("{}", { headers: { "Content-Type": "application/json" } }) },
])("keeps the form and works on when the session that is asked again $session", async ({ answer }) => {
  const { release } = await saveWithLostSession();

  release(answer);

  await expect.element(alert).toHaveTextContent(failedText);
  await expect.element(page.getByText("Trace ID: 00-mock-trace-02", { exact: true })).toBeVisible();
  await expect.element(nameField).toHaveValue("Ada Lovelace");
  expect(libraryReads()).toBe(1);
  await applyLibraryMock({ calls: { saveProfile: "ok" } });
  await save.click();
  await expect.element(page.getByRole("button", { name: "Edit Profile", exact: true })).toHaveFocus();
  await expect.element(page.getByText("Ada Lovelace", { exact: true })).toBeVisible();
});

test("keeps the typed text when the session is asked again and nothing is saved", async () => {
  const { queryClient } = await renderForm("Ada Lovelace");

  await markSessionStale(queryClient);

  await expect.element(nameField).toHaveValue("Ada Lovelace");
  expect(libraryReads()).toBe(1);
});

test("drops the form and its text when the session that is asked again names another account", async () => {
  const { release } = await saveWithLostSession();
  await applyLibraryMock({ library: "empty" });
  await applyAccountMock({ session: "signed-in-as-another" });

  release(undefined);

  await expect.element(page.getByRole("button", { name: "Add your profile", exact: true })).toBeVisible();
  await expect.element(page.getByRole("form")).not.toBeInTheDocument();
  await expect.element(alert).not.toBeInTheDocument();
  expect(document.body.textContent).not.toContain("Ada");
  expect(sentLibraryRequests()).toHaveLength(1);
});

test("a form that was typed on while it was saved holds the way out, and lets it go after the next save", async () => {
  await renderForm("Ada Lovelace", "loading");
  await save.click();
  await expect.poll(() => sentLibraryRequests().length).toBe(1);
  await nameField.fill("Ada King");
  await applyLibraryMock({ calls: { saveProfile: "ok" } });
  releaseHeldLibraryRequests();
  await expect.element(page.getByText(/^What you wrote first is saved\./u)).toBeVisible();

  await accountLink.click();
  await expect.element(alert).toHaveTextContent(finishFirst);
  await expect.element(save).toHaveFocus();
  window.history.back();
  await waitForArrival();
  await expect.element(nameField).toHaveValue("Ada King");
  expect(window.location.pathname).toBe("/library");

  await save.click();
  await expect.element(page.getByText("Ada King", { exact: true })).toBeVisible();
  await accountLink.click();
  await expect.element(accountPage).toBeVisible();
});
