import {
  appOrigin,
  continueWithGoogleAs,
  expectResumesPage,
  goToAccount,
  googleSignUpPage,
  newAddress,
  sendSignInForm,
  sessionStateOf,
  signOut,
  signUp,
  signUpWithGoogle,
  testPassword,
} from "./account.ts";
import { expect, test } from "./fixtures.ts";

const signUpPath = "/sign-up";
const signInPath = "/sign-in";
const termsPath = "/terms";
const signInWithTerms = "/sign-in?returnTo=%2Fterms";

const signUpTitle = "Create your account";
const termsTitle = "Terms of Service";
const wrongCredentials = "The e-mail address or the password is wrong. Check both and try again.";

test("a visitor signs up with Google and must accept the documents", async ({ page }) => {
  const address = newAddress();
  const main = page.getByRole("main");
  const consent = main.getByRole("checkbox", { name: googleSignUpPage.consent, exact: true });
  const createAccount = main.getByRole("button", { name: googleSignUpPage.createAccount, exact: true });
  await page.goto(signUpPath);

  await continueWithGoogleAs(page, { email: address });

  await expect(page).toHaveURL(`${appOrigin()}${googleSignUpPage.path}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(googleSignUpPage.title);
  await expect(main.getByText(address, { exact: true })).toBeVisible();
  await expect(consent).not.toBeChecked();
  expect(await sessionStateOf(page)).toBe("SignedOut");

  await createAccount.click();

  await expect(main.getByText(googleSignUpPage.consentRequired, { exact: true })).toBeVisible();
  await expect(consent).toBeFocused();
  await expect(page).toHaveURL(`${appOrigin()}${googleSignUpPage.path}`);
  expect(await sessionStateOf(page)).toBe("SignedOut");

  await consent.check();
  await createAccount.click();

  await expectResumesPage(page);
  expect(await sessionStateOf(page)).toBe("SignedIn");

  await goToAccount(page, address);
});

test("a Google sign-in reaches the same account every time", async ({ page }) => {
  const address = newAddress();
  await signUpWithGoogle(page, address);

  for (const trip of ["the first sign-in", "the second sign-in"]) {
    await signOut(page);
    expect(await sessionStateOf(page), `the session before ${trip}`).toBe("SignedOut");
    await page.goto(signInPath);

    await continueWithGoogleAs(page, { email: address });

    await expectResumesPage(page);
    expect(await sessionStateOf(page), `the session after ${trip}`).toBe("SignedIn");

    await goToAccount(page, address);
  }
});

test("a Google sign-in with a return address lands there", async ({ page }) => {
  const address = newAddress();
  await signUpWithGoogle(page, address);
  await signOut(page);
  await page.goto(signInWithTerms);

  await continueWithGoogleAs(page, { email: address });

  await expect(page).toHaveURL(`${appOrigin()}${termsPath}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(termsTitle);
  expect(await sessionStateOf(page)).toBe("SignedIn");
});

test("a Google sign-up replaces an unverified account of the address", async ({ page }) => {
  const address = newAddress();
  await signUp(page, address);

  await signUpWithGoogle(page, address);
  await signOut(page);
  await sendSignInForm(page, address, testPassword);

  await expect(page.getByRole("main").getByText(wrongCredentials, { exact: true })).toBeVisible();
  expect(await sessionStateOf(page)).toBe("SignedOut");
});

test("the consent page without a pending sign-up shows the way back", async ({ page }) => {
  const main = page.getByRole("main");

  await page.goto(googleSignUpPage.path);

  await expect(main.getByText(googleSignUpPage.ended, { exact: true })).toBeVisible();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(googleSignUpPage.title);
  await expect(main.getByRole("checkbox")).toHaveCount(0);

  await main.getByRole("link", { name: googleSignUpPage.back, exact: true }).click();

  await expect(page).toHaveURL(`${appOrigin()}${signUpPath}`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(signUpTitle);
});

test("a signed-in user is sent from the consent page to the list of the resumes", async ({ page }) => {
  await signUpWithGoogle(page, newAddress());

  await page.goto(googleSignUpPage.path);

  await expectResumesPage(page);
  expect(await sessionStateOf(page)).toBe("SignedIn");
});
