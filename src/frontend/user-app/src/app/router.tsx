import { useQuery } from "@tanstack/react-query";
import { createRootRoute, createRoute, createRouter, getRouteApi } from "@tanstack/react-router";
import { sessionQueryOptions } from "@/api";
import {
  AccountScreen,
  ForgotPasswordScreen,
  GoogleSignUpScreen,
  ResetPasswordScreen,
  SignInScreen,
  SignUpScreen,
  VerifyEmailScreen,
} from "@/features/account";
import { PrivacyScreen, TermsScreen } from "@/features/legal";
import { LibraryScreen } from "@/features/library";
import { StartScreen } from "@/features/start";
import { ErrorScreen, NotFoundScreen } from "./fallback-screens";
import { RootLayout } from "./root-layout";
import { RequireSession, VisitorOnly } from "./session-guards";
import { usePageOfAccount } from "./user-data-rule";

/**
 * The search value of a page that shows the result of a trip to Google: the account page has this one value, and
 * the sign-in page has it beside its return address.
 */
interface GoogleSearch {
  /** The result of a trip to Google, as the callback of the server wrote it into the address: any text. */
  readonly google?: string;
}

/**
 * The search values of the sign-in page.
 */
interface SignInSearch extends GoogleSearch {
  /** The return address: where the visitor came from, as the address bar holds it. */
  readonly returnTo?: string;
}

/**
 * Reads the `google` value of the address of a page, and drops every other search value. The value is not checked
 * here: the page decides whether it is one of its result codes. It is kept whatever it holds, so the page reads it
 * and removes it from the address; one that is no text can be no code, and is kept as an empty text.
 *
 * @param search - The search values of the address, as the router parsed them.
 * @returns The `google` value when the address holds one.
 */
const readGoogleSearch = ({ google }: Readonly<Record<string, unknown>>): GoogleSearch =>
  google === undefined ? {} : { google: typeof google === "string" ? google : "" };

/**
 * Reads the search values of the sign-in page from the address: the two optional texts `returnTo` and `google`.
 * A `returnTo` that is no text and every other search value are dropped. Neither text is checked here: the guard
 * of the page decides whether the return address is a page of the app, and the page notice decides whether the
 * `google` value, which {@link readGoogleSearch} reads, is a result code of the page.
 *
 * @param search - The search values of the address, as the router parsed them.
 * @returns The return address when the address holds one as a text, and the `google` value when it holds one.
 */
const readSignInSearch = (search: Readonly<Record<string, unknown>>): SignInSearch => {
  const { returnTo } = search;

  return { ...(typeof returnTo === "string" ? { returnTo } : {}), ...readGoogleSearch(search) };
};

const signInRouteApi = getRouteApi("/sign-in");

const accountRouteApi = getRouteApi("/account");

/**
 * The sign-up page inside the guard for visitors: a signed-in user is sent to `/account`.
 *
 * @returns The guard around the sign-up screen.
 */
const SignUpPage = () => (
  <VisitorOnly>
    <SignUpScreen />
  </VisitorOnly>
);

/**
 * The consent page of a Google sign-up inside the guard for visitors. A visitor sees it at once, before the session
 * answer is there. A signed-in user is sent to `/account` with a move that replaces the entry in the history: so the
 * page is left as soon as the sign-up it sends went well and the session answer says so.
 *
 * @returns The guard around the consent screen.
 */
const GoogleSignUpPage = () => (
  <VisitorOnly>
    <GoogleSignUpScreen />
  </VisitorOnly>
);

/**
 * The sign-in page inside the guard for visitors, which gets the return address of the page: a signed-in user is
 * sent there when it is a page of the app, else to `/account`. The screen gets the same value as it is, and only
 * passes it on to the start of a trip to Google; the guard alone decides whether it is followed.
 *
 * The screen also gets the `google` value of the address, the result of a trip to Google, and shows its text.
 * When the screen has read the value, the page moves to `/sign-in` with the return address it holds and without
 * the value. The move replaces the entry in the browser's history, so a reload and "Back" do not show the text
 * again, and it changes no path, so it moves no focus.
 *
 * The screen gets the value only when the session answer says signed out or the session request has failed. The
 * screen itself is on the page before that, so without the wait a signed-in user would see and hear the text of a
 * result and then be moved on by the guard, whose move carries no `google` value.
 *
 * @returns The guard around the sign-in screen.
 */
const SignInPage = () => {
  const { returnTo, google } = signInRouteApi.useSearch();
  const navigate = signInRouteApi.useNavigate();
  const { data: session, isError } = useQuery(sessionQueryOptions());
  const isVisitor = session === undefined ? isError : session.state === "SignedOut";

  const removeGoogle = (): void => {
    void navigate({ to: "/sign-in", search: returnTo === undefined ? {} : { returnTo }, replace: true });
  };

  return (
    <VisitorOnly returnTo={returnTo}>
      <SignInScreen returnTo={returnTo} google={isVisitor ? google : undefined} onGoogleRead={removeGoogle} />
    </VisitorOnly>
  );
};

/**
 * The account page inside the guard for a session: a visitor is sent to `/sign-in`, by a move that carries the
 * path of the page as the return address and no `google` value.
 *
 * The screen gets the `google` value of the address, the result of a trip to Google that connects a Google
 * account, and shows its text in the Google row of the section "Ways to sign in". When the screen has read the
 * value, the page moves to `/account` without the value. The move replaces the entry in the browser's history, so
 * a reload and "Back" do not show the text again, and it changes no path, so it moves no focus.
 *
 * The screen has the number of `usePageOfAccount` as its key, so another account gets a page of its own.
 *
 * @returns The guard around the account screen.
 */
const AccountPage = () => {
  const { google } = accountRouteApi.useSearch();
  const navigate = accountRouteApi.useNavigate();
  const pageOfAccount = usePageOfAccount();

  const removeGoogle = (): void => {
    void navigate({ to: "/account", search: {}, replace: true });
  };

  return (
    <RequireSession>
      <AccountScreen key={pageOfAccount} google={google} onGoogleRead={removeGoogle} />
    </RequireSession>
  );
};

/**
 * The library page inside the guard for a session: a visitor is sent to `/sign-in`, by a move that carries the path of
 * the page as the return address. The screen has the number of `usePageOfAccount` as its key, so another account gets
 * a page of its own.
 *
 * @returns The guard around the library screen.
 */
const LibraryPage = () => {
  const pageOfAccount = usePageOfAccount();

  return (
    <RequireSession>
      <LibraryScreen key={pageOfAccount} />
    </RequireSession>
  );
};

const rootRoute = createRootRoute({
  component: RootLayout,
});

const indexRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/",
  component: StartScreen,
});

const termsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/terms",
  component: TermsScreen,
});

const privacyRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/privacy",
  component: PrivacyScreen,
});

const signUpRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/sign-up",
  component: SignUpPage,
});

const googleSignUpRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/sign-up/google",
  component: GoogleSignUpPage,
});

const signInRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/sign-in",
  validateSearch: readSignInSearch,
  component: SignInPage,
});

const forgotPasswordRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/forgot-password",
  component: ForgotPasswordScreen,
});

const resetPasswordRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/reset-password",
  component: ResetPasswordScreen,
});

const verifyEmailRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/verify-email",
  component: VerifyEmailScreen,
});

const accountRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/account",
  validateSearch: readGoogleSearch,
  component: AccountPage,
});

const libraryRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/library",
  component: LibraryPage,
});

const routeTree = rootRoute.addChildren([
  indexRoute,
  termsRoute,
  privacyRoute,
  signUpRoute,
  googleSignUpRoute,
  signInRoute,
  forgotPasswordRoute,
  resetPasswordRoute,
  verifyEmailRoute,
  accountRoute,
  libraryRoute,
]);

/**
 * The app's router: a code-based TanStack Router route tree whose root renders the page header and the page's `main`
 * landmark. The `/` route renders the start screen, `StartScreen` of the `start` feature, inside the page box.
 * The `/terms` and `/privacy` routes render the two document pages, `TermsScreen` and `PrivacyScreen` of the
 * `legal` feature. Seven routes render the pages of the `account` feature: `/sign-up` (`SignUpScreen`),
 * `/sign-up/google` (`GoogleSignUpScreen`), `/sign-in` (`SignInScreen`), `/forgot-password`
 * (`ForgotPasswordScreen`), `/reset-password` (`ResetPasswordScreen`), `/verify-email` (`VerifyEmailScreen`) and
 * `/account` (`AccountScreen`). The `/library` route renders `LibraryScreen` of the `library` feature.
 *
 * Five routes render their screen inside a guard of `session-guards.tsx`, and both guards read the app's one
 * session query. `/account` and `/library` are inside `RequireSession`: a visitor is sent to `/sign-in`. `/sign-up`,
 * `/sign-up/google` and `/sign-in` are inside `VisitorOnly`: they show at once, and a signed-in user is sent on,
 * from `/sign-up` and from `/sign-up/google` to `/account` and from `/sign-in` to its return address. Every other
 * page is shown to a visitor and to a signed-in user alike. `/sign-up/google` is the consent page of a Google
 * sign-up: the server opens it after a trip to Google, and it has no search values.
 * Two routes have search values, `/sign-in` and `/account`. The optional text `returnTo` of `/sign-in` is the
 * return address, which the guard uses only when it is a page of `returnPaths`. The optional text `google` of both
 * routes is the result of a trip to Google: `/sign-in` shows the text of a result code of a sign-in, `/account`
 * shows the text of a result code of a connect in the Google row of its section, and each removes the value from
 * its address with a replacing move, whatever it holds. A new route is added to `returnPaths` too, unless it is a
 * page for visitors only.
 *
 * An address with no route renders `NotFoundScreen` and a screen that fails to render is replaced by `ErrorScreen`,
 * both with texts of the translation files, so the router's built-in English texts never reach the page.
 */
export const router = createRouter({
  routeTree,
  defaultNotFoundComponent: NotFoundScreen,
  defaultErrorComponent: ErrorScreen,
});

declare module "@tanstack/react-router" {
  interface Register {
    router: typeof router;
  }
}
