import { createRootRoute, createRoute, createRouter, getRouteApi } from "@tanstack/react-router";
import {
  AccountScreen,
  ForgotPasswordScreen,
  ResetPasswordScreen,
  SignInScreen,
  SignUpScreen,
  VerifyEmailScreen,
} from "@/features/account";
import { PrivacyScreen, TermsScreen } from "@/features/legal";
import { StartScreen } from "@/features/start";
import { ErrorScreen, NotFoundScreen } from "./fallback-screens";
import { RootLayout } from "./root-layout";
import { RequireSession, VisitorOnly } from "./session-guards";

/**
 * The search values of the sign-in page.
 */
interface SignInSearch {
  /** The return address: where the visitor came from, as the address bar holds it. */
  readonly returnTo?: string;
}

/**
 * Reads the search values of the sign-in page from the address: the one optional text `returnTo`. A value that is no
 * text and every other search value are dropped. The text is not checked here: the guard of the page decides
 * whether it is a page of the app.
 *
 * @param search - The search values of the address, as the router parsed them.
 * @returns The return address when the address holds one as a text, else no value.
 */
const readSignInSearch = (search: Readonly<Record<string, unknown>>): SignInSearch =>
  typeof search["returnTo"] === "string" ? { returnTo: search["returnTo"] } : {};

const signInRouteApi = getRouteApi("/sign-in");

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
 * The sign-in page inside the guard for visitors, which gets the return address of the page: a signed-in user is
 * sent there when it is a page of the app, else to `/account`. The screen gets the same value as it is, and only
 * passes it on to the start of a trip to Google; the guard alone decides whether it is followed.
 *
 * @returns The guard around the sign-in screen.
 */
const SignInPage = () => {
  const { returnTo } = signInRouteApi.useSearch();

  return (
    <VisitorOnly returnTo={returnTo}>
      <SignInScreen returnTo={returnTo} />
    </VisitorOnly>
  );
};

/**
 * The account page inside the guard for a session: a visitor is sent to `/sign-in`.
 *
 * @returns The guard around the account screen.
 */
const AccountPage = () => (
  <RequireSession>
    <AccountScreen />
  </RequireSession>
);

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
  component: AccountPage,
});

const routeTree = rootRoute.addChildren([
  indexRoute,
  termsRoute,
  privacyRoute,
  signUpRoute,
  signInRoute,
  forgotPasswordRoute,
  resetPasswordRoute,
  verifyEmailRoute,
  accountRoute,
]);

/**
 * The app's router: a code-based TanStack Router route tree whose root renders the page header and the page's `main`
 * landmark. The `/` route renders the start screen, `StartScreen` of the `start` feature, inside the page box.
 * The `/terms` and `/privacy` routes render the two document pages, `TermsScreen` and `PrivacyScreen` of the
 * `legal` feature. Six routes render the pages of the `account` feature: `/sign-up` (`SignUpScreen`), `/sign-in`
 * (`SignInScreen`), `/forgot-password` (`ForgotPasswordScreen`), `/reset-password` (`ResetPasswordScreen`),
 * `/verify-email` (`VerifyEmailScreen`) and `/account` (`AccountScreen`).
 *
 * Three routes render their screen inside a guard of `session-guards.tsx`, and both guards read the app's one
 * session query. `/account` is inside `RequireSession`: a visitor is sent to `/sign-in`. `/sign-up` and `/sign-in`
 * are inside `VisitorOnly`: they show at once, and a signed-in user is sent on, from `/sign-up` to `/account` and
 * from `/sign-in` to its return address. Every other page is shown to a visitor and to a signed-in user alike.
 * `/sign-in` is the only route with a search value: the one optional text `returnTo`, the return address, which the
 * guard uses only when it is a page of `returnPaths`. A new route is added to that list too, unless it is a page
 * for visitors only.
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
