import { Link } from "@tanstack/react-router";
import { afterEach, expect, test } from "vitest";
import { userEvent } from "vitest/browser";
import { setLanguage } from "@/shared/i18n";
import * as accountFeature from "./index";
import { renderScreen } from "./screen-harness";

afterEach(() => {
  window.localStorage.clear();
});

/**
 * The fragment of a link of an e-mail: the account id and the token, as the reset page and the verification page
 * read them.
 */
const linkFragment = "#id=6f1c2a34-9b7e-4c1d-8a55-0e3f9d2b7c10&token=a-token-of-the-link";

/**
 * The six pages of the feature: the path, the fragment a test opens the page with, the screen, and the title in both
 * languages. The reset page and the verification page are opened as an e-mail opens them, with the fragment of a
 * link.
 */
const pageCases = [
  {
    path: "/sign-up",
    fragment: "",
    Screen: accountFeature.SignUpScreen,
    titles: ["Create your account", "Crea tu cuenta"],
  },
  { path: "/sign-in", fragment: "", Screen: accountFeature.SignInScreen, titles: ["Sign in", "Iniciar sesión"] },
  {
    path: "/forgot-password",
    fragment: "",
    Screen: accountFeature.ForgotPasswordScreen,
    titles: ["Forgot your password?", "¿Olvidaste tu contraseña?"],
  },
  {
    path: "/reset-password",
    fragment: linkFragment,
    Screen: accountFeature.ResetPasswordScreen,
    titles: ["Set a new password", "Crea una nueva contraseña"],
  },
  {
    path: "/verify-email",
    fragment: linkFragment,
    Screen: accountFeature.VerifyEmailScreen,
    titles: ["E-mail verification", "Verificación del correo electrónico"],
  },
  { path: "/account", fragment: "", Screen: accountFeature.AccountScreen, titles: ["Your account", "Tu cuenta"] },
] as const;

const moveText = "Move to the sign-in page";

test("the feature exports its six screens and nothing else", () => {
  expect(Object.keys(accountFeature).sort()).toEqual([
    "AccountScreen",
    "ForgotPasswordScreen",
    "ResetPasswordScreen",
    "SignInScreen",
    "SignUpScreen",
    "VerifyEmailScreen",
  ]);
});

test.for(pageCases)(
  "the page at $path shows its title as the one h1, in English and in Spanish",
  async ({ path, fragment, Screen, titles: [english, spanish] }) => {
    const { screen } = await renderScreen(<Screen />, { path: `${path}${fragment}` });

    await expect.element(screen.getByRole("heading", { level: 1, name: english, exact: true })).toBeVisible();
    expect(screen.getByRole("heading", { level: 1 }).elements()).toHaveLength(1);

    await setLanguage("es");

    await expect.element(screen.getByRole("heading", { level: 1, name: spanish, exact: true })).toBeVisible();
    expect(screen.getByRole("heading", { level: 1 }).elements()).toHaveLength(1);
  },
);

test("the harness opens the screen at its address and keeps the fragment of a link", async () => {
  const { screen, router } = await renderScreen(<p>{moveText}</p>, { path: `/reset-password${linkFragment}` });

  await expect.element(screen.getByText(moveText, { exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe("/reset-password");
  expect(`#${router.state.location.hash}`).toBe(linkFragment);
});

test("the harness shows the path the app moved to", async () => {
  const { screen, router } = await renderScreen(<Link to="/sign-in">{moveText}</Link>, { path: "/sign-up" });

  await userEvent.click(screen.getByRole("link", { name: moveText, exact: true }));

  await expect.element(screen.getByText("/sign-in", { exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe("/sign-in");
  expect(screen.container.querySelector("a")).toBeNull();
});
