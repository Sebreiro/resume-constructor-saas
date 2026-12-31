import { createRootRoute, createRoute, createRouter } from "@tanstack/react-router";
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
  component: SignUpScreen,
});

const signInRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/sign-in",
  component: SignInScreen,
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
  component: AccountScreen,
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
 * `/verify-email` (`VerifyEmailScreen`) and `/account` (`AccountScreen`). No route has a guard or a search parameter:
 * every page is shown to a visitor and to a signed-in user alike. An address with no route renders `NotFoundScreen`
 * and a screen that fails to render is replaced by `ErrorScreen`, both with texts of the translation files, so the
 * router's built-in English texts never reach the page.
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
