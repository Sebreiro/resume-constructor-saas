import type { Page } from "@playwright/test";
import {
  addPassword,
  appOrigin,
  connectGoogle,
  connectResultTexts,
  continueWithGoogle,
  continueWithGoogleAs,
  expectAccountPage,
  expectFocusOn,
  expectResumesPage,
  goToAccount,
  googleResultTexts,
  googleSignUpPage,
  makeVerifiedAccount,
  newAddress,
  passStandIn,
  reachableStops,
  requestsTo,
  sessionStateOf,
  signIn,
  signUpWithGoogle,
  standInPage,
  stopsThrough,
  tabReachesLinks,
  tabThrough,
  testPassword,
  wayInGroup,
  waysInHeading,
  waysInSection,
} from "./account.ts";
import type { FocusStop } from "./account.ts";
import { expect, test } from "./fixtures.ts";

const signInPath = "/sign-in";
const signUpPath = "/sign-up";
const accountPath = "/account";

const signInRoute = "/api/account/sign-in";
const googleStartRoute = "/api/account/google/start";
const googleSignUpRoute = "/api/account/google/sign-up";
const setPasswordRoute = "/api/account/set-password";
const removePasswordRoute = "/api/account/remove-password";
const unlinkRoute = "/api/account/google/unlink";

const wrongCredentials = "The e-mail address or the password is wrong. Check both and try again.";

const productName: FocusStop = { landmark: "banner", role: "link", name: "Resume Constructor" };
const languageSelect: FocusStop = { landmark: "banner", role: "combobox", name: "Language" };

const visitorHeader: readonly FocusStop[] = [
  productName,
  { landmark: "banner", role: "link", name: "Sign in" },
  { landmark: "banner", role: "link", name: "Sign up" },
  languageSelect,
];

const memberHeader: readonly FocusStop[] = [
  productName,
  { landmark: "banner", role: "link", name: "Resumes" },
  { landmark: "banner", role: "link", name: "Library" },
  { landmark: "banner", role: "link", name: "Account" },
  { landmark: "banner", role: "button", name: "Sign out" },
  languageSelect,
];

const footer: readonly FocusStop[] = [
  { landmark: "contentinfo", role: "link", name: "Terms of Service" },
  { landmark: "contentinfo", role: "link", name: "Privacy Policy" },
];

const emailField: FocusStop = { landmark: "main", role: "textbox", name: "E-mail address" };
const passwordField: FocusStop = { landmark: "main", role: "textbox", name: "Password" };
const showPassword: FocusStop = { landmark: "main", role: "checkbox", name: "Show password" };
const signInButton: FocusStop = { landmark: "main", role: "button", name: "Sign in" };
const googleButton: FocusStop = { landmark: "main", role: "button", name: continueWithGoogle };
const consentBox: FocusStop = { landmark: "main", role: "checkbox", name: googleSignUpPage.consent };
const createAccount: FocusStop = { landmark: "main", role: "button", name: googleSignUpPage.createAccount };

const documentLinks: readonly FocusStop[] = [
  { landmark: "main", role: "link", name: "Terms of Service" },
  { landmark: "main", role: "link", name: "Privacy Policy" },
];

const signInStops: readonly FocusStop[] = [
  ...visitorHeader,
  emailField,
  passwordField,
  showPassword,
  signInButton,
  googleButton,
];

const signUpStops: readonly FocusStop[] = [
  ...visitorHeader,
  emailField,
  passwordField,
  showPassword,
  consentBox,
  ...documentLinks,
  createAccount,
  googleButton,
];

/**
 * Every stop of the consent page of a Google sign-up in its form state, in the reading order.
 */
const consentStops: readonly FocusStop[] = [
  ...visitorHeader,
  consentBox,
  ...documentLinks,
  createAccount,
  { landmark: "main", role: "link", name: googleSignUpPage.back },
  ...footer,
];

const resumesTitle: FocusStop = { landmark: "main", role: "heading", name: "Your resumes" };
const waysInTitle: FocusStop = { landmark: "main", role: "heading", name: waysInSection.title };
const newPasswordField: FocusStop = { landmark: "main", role: "textbox", name: waysInSection.newPassword };
const addPasswordButton: FocusStop = { landmark: "main", role: "button", name: waysInSection.addPassword };
const removePasswordButton: FocusStop = { landmark: "main", role: "button", name: waysInSection.removePassword };
const connectButton: FocusStop = { landmark: "main", role: "button", name: waysInSection.connectGoogle };
const disconnectButton: FocusStop = { landmark: "main", role: "button", name: waysInSection.disconnectGoogle };

/**
 * Every stop of the account page for each set of ways in, in the reading order: the control of the Password row,
 * then the button of the Google row. The button of the last way in is unavailable and stays a stop.
 */
const accountStops = {
  googleOnly: [...memberHeader, newPasswordField, showPassword, addPasswordButton, disconnectButton, ...footer],
  passwordOnly: [...memberHeader, removePasswordButton, connectButton, ...footer],
  both: [...memberHeader, removePasswordButton, disconnectButton, ...footer],
} as const satisfies Record<string, readonly FocusStop[]>;

/**
 * The narrow window of the design contract: 320 px wide.
 */
const narrowWindow = { width: 320, height: 640 } as const;

/**
 * The Spanish texts a page of this phase shows, for the tests of the narrow window: they say that the page is in
 * Spanish and in the state the test means.
 */
const spanish = {
  accountExists: [
    "Ya existe una cuenta con el correo electrónico de esta cuenta de Google,",
    "y esta cuenta de Google no está conectada a ella.",
    "Inicia sesión con tu contraseña, o restablécela, y después conecta Google en la página de tu cuenta.",
  ].join(" "),
  connected:
    "Google está conectado. Ya puedes iniciar sesión con Google. Se cerró la sesión en tus otros dispositivos.",
  continueWithGoogle: "Continuar con Google",
  createAccount: "Crear cuenta",
  consentTitle: "Crear cuenta con Google",
  waysInTitle: "Formas de iniciar sesión",
  addPassword: "Añadir una contraseña",
  removePassword: "Quitar la contraseña",
  passwordOnly: "La contraseña es tu única forma de iniciar sesión. Conecta Google primero y después podrás quitarla.",
  connectGoogle: "Conectar Google",
  disconnectGoogle: "Desconectar Google",
  googleOnly:
    "Google es tu única forma de iniciar sesión. Añade una contraseña primero y después podrás desconectarlo.",
} as const;

/**
 * Waits for the items of the header, which come with the session answer, so the tab order of the page is settled
 * before the first key.
 *
 * @param page - The page of the test.
 * @param stops - The stops of the page, in order.
 */
const expectHeader = async (page: Page, stops: readonly FocusStop[]): Promise<void> => {
  const header = page.getByRole("banner");
  for (const { role, name } of stops.filter(({ landmark }) => landmark === "banner")) {
    await expect(header.getByRole(role, { name, exact: true })).toBeVisible();
  }
};

/**
 * Opens a page of the app for a keyboard test, with the tab order settled before the first key. Focus starts at the
 * top of the page, because the page is loaded anew.
 *
 * @param page - The page of the test.
 * @param path - The path to open.
 * @param stops - The stops of the page, in order.
 * @returns The stops the Tab key reaches in the browser of the test.
 */
const openForKeyboard = async (
  page: Page,
  path: string,
  stops: readonly FocusStop[],
): Promise<readonly FocusStop[]> => {
  const reachesLinks = await tabReachesLinks(page);
  await page.goto(path);
  await expectHeader(page, stops);
  return reachableStops(stops, reachesLinks);
};

/**
 * Sees that the app moved no focus on a page that a redirect from the provider opened: the focused element is the
 * body of the document, as after any first load, and the first Tab stops on the first stop of the page. The test
 * has seen the page in its settled state before, so a late move of focus would have happened by then.
 *
 * @param page - The page of the test.
 * @param stops - The stops of the page the Tab key reaches, in order.
 */
const expectNoFocusMoved = async (page: Page, stops: readonly FocusStop[]): Promise<void> => {
  expect(await page.evaluate(() => document.activeElement === document.body), "focus is on no element").toBe(true);

  await tabThrough(page, stops.slice(0, 1));
};

/**
 * Walks with Tab from the top of a page to its submit button and then to "Continue with Google", which must be the
 * very next stop, and presses Enter on it. It ends on the page of the stand-in.
 *
 * @param page - A page opened with {@link openForKeyboard}.
 * @param stops - The stops of the page the Tab key reaches, in order.
 * @param submit - The submit button of the form of the page.
 */
const startTripByKeyboard = async (page: Page, stops: readonly FocusStop[], submit: FocusStop): Promise<void> => {
  await tabThrough(page, stopsThrough(stops, submit));
  await tabThrough(page, [googleButton]);
  await page.keyboard.press("Enter");

  await expect(page.getByRole("heading", { level: 1, name: standInPage.title, exact: true })).toBeVisible();
  const address = new URL(page.url());
  expect(address.origin).toBe(appOrigin());
  expect(address.pathname.startsWith(standInPage.pathStart)).toBe(true);
};

/**
 * Waits for the consent page in its form state after a trip to Google: its address, the e-mail address the provider
 * reported, the box not ticked, and the items of the header.
 *
 * @param page - The page of the test.
 * @param address - The e-mail address the provider reported.
 */
const expectConsentPage = async (page: Page, address: string): Promise<void> => {
  await expect(page).toHaveURL(`${appOrigin()}${googleSignUpPage.path}`);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
  await expect(page.getByRole("checkbox", { name: consentBox.name, exact: true })).not.toBeChecked();
  await expectHeader(page, consentStops);
};

/**
 * Makes a trip to Google from the sign-up page with a new address, to the consent page in its form state. Focus is
 * at the top of the page afterwards, because the redirect loads the page anew.
 *
 * @param page - The page of the test.
 * @returns The stops of the consent page the Tab key reaches in the browser of the test, in order.
 */
const openConsentPage = async (page: Page): Promise<readonly FocusStop[]> => {
  const address = newAddress();
  const reachesLinks = await tabReachesLinks(page);
  await page.goto(signUpPath);
  await continueWithGoogleAs(page, { email: address });
  await expectConsentPage(page, address);
  return reachableStops(consentStops, reachesLinks);
};

/**
 * Opens the account page of the signed-in user for a keyboard test, and waits for the rows of the section "Ways to
 * sign in", which come with an answer of their own.
 *
 * @param page - The page of a signed-in user.
 * @param stops - The stops of the account page for the ways in of the account, in order.
 * @returns The stops the Tab key reaches in the browser of the test.
 */
const openAccountForKeyboard = async (page: Page, stops: readonly FocusStop[]): Promise<readonly FocusStop[]> => {
  const reached = await openForKeyboard(page, accountPath, stops);
  await expect(wayInGroup(page, "google").getByRole("button")).toBeVisible();
  return reached;
};

/**
 * Sees that the open page is as wide as a window of 320 px and not wider, so nothing of it scrolls sideways.
 *
 * @param page - The page of the test, in the narrow window.
 * @param when - The state of the page, for the message of a failure.
 */
const expectNoSidewaysScroll = async (page: Page, when: string): Promise<void> => {
  const widths = await page.evaluate(() => ({
    window: window.innerWidth,
    shown: document.documentElement.clientWidth,
    content: document.documentElement.scrollWidth,
  }));

  expect(widths.window, `the width of the window ${when}`).toBe(narrowWindow.width);
  expect(widths.content, `the width of the page ${when}`).toBeLessThanOrEqual(widths.shown);
};

/**
 * Makes the window 320 px wide and sees that the open page does not scroll sideways, in English and then, chosen
 * with the language select, in Spanish.
 *
 * @param page - The page of the test, in English and in the state to look at.
 * @param texts - Texts of the main part of the page in Spanish.
 */
const expectFitsNarrowWindow = async (page: Page, texts: readonly string[]): Promise<void> => {
  await page.setViewportSize(narrowWindow);
  await expectNoSidewaysScroll(page, "in English");

  await page.getByRole("combobox", { name: languageSelect.name, exact: true }).selectOption({ label: "Español" });

  await expect(page.locator("html")).toHaveAttribute("lang", "es");
  for (const text of texts) {
    await expect(page.getByRole("main").getByText(text, { exact: true })).toBeVisible();
  }
  await expectNoSidewaysScroll(page, "in Spanish");
};

test("on the sign-in page Tab reaches Continue with Google after the submit button, and Enter starts the trip", async ({
  page,
}) => {
  const stops = await openForKeyboard(page, signInPath, signInStops);

  await startTripByKeyboard(page, stops, signInButton);
});

test("on the sign-up page Tab reaches Continue with Google after the submit button, and Enter starts the trip", async ({
  page,
}) => {
  const stops = await openForKeyboard(page, signUpPath, signUpStops);

  await startTripByKeyboard(page, stops, createAccount);
});

test("Enter in a field of the sign-in form never starts a Google trip", async ({ page }) => {
  const signIns = requestsTo(page, signInRoute);
  const starts = requestsTo(page, googleStartRoute);
  const stops = await openForKeyboard(page, signInPath, signInStops);
  await tabThrough(page, stopsThrough(stops, emailField));
  await page.keyboard.type(newAddress());
  await tabThrough(page, [passwordField]);
  await page.keyboard.type(testPassword);

  await page.keyboard.press("Enter");

  await expect(page.getByRole("main").getByText(wrongCredentials, { exact: true })).toBeVisible();
  await expect(page).toHaveURL(`${appOrigin()}${signInPath}`);
  expect(signIns).toEqual(["POST"]);
  expect(starts).toEqual([]);
});

test("a Google sign-up with the keyboard alone", async ({ page }) => {
  const address = newAddress();
  const signUps = requestsTo(page, googleSignUpRoute);
  const reachesLinks = await tabReachesLinks(page);
  await page.goto(signUpPath);
  await expectHeader(page, signUpStops);
  await startTripByKeyboard(page, reachableStops(signUpStops, reachesLinks), createAccount);

  await passStandIn(page, { email: address });

  const stops = reachableStops(consentStops, reachesLinks);
  await expectConsentPage(page, address);
  await expectNoFocusMoved(page, stops);

  await tabThrough(page, stopsThrough(stops, consentBox, stops[0]));
  await page.keyboard.press("Space");
  await expect(page.getByRole("checkbox", { name: consentBox.name, exact: true })).toBeChecked();
  await tabThrough(page, stopsThrough(stops, createAccount, consentBox));
  await page.keyboard.press("Enter");

  await expectResumesPage(page);
  await expectFocusOn(page, resumesTitle);
  expect(signUps).toEqual(["POST"]);

  await goToAccount(page, address);
});

test("Enter on the consent box without the tick sends nothing and shows a new alert each time", async ({ page }) => {
  const signUps = requestsTo(page, googleSignUpRoute);
  const stops = await openConsentPage(page);
  const alert = page.getByRole("main").getByRole("alert");
  await tabThrough(page, stopsThrough(stops, consentBox));

  await page.keyboard.press("Enter");

  await expect(alert).toHaveText(googleSignUpPage.consentRequired);
  await expectFocusOn(page, consentBox);
  const firstAlert = await alert.elementHandle();

  await page.keyboard.press("Enter");

  await expect.poll(() => firstAlert.evaluate((node) => node.isConnected)).toBe(false);
  await expect(alert).toHaveText(googleSignUpPage.consentRequired);
  await expectFocusOn(page, consentBox);
  await expect(page.getByRole("checkbox", { name: consentBox.name, exact: true })).not.toBeChecked();
  await expect(page).toHaveURL(`${appOrigin()}${googleSignUpPage.path}`);
  expect(signUps).toEqual([]);
});

test("the tab order of the consent page follows the reading order", async ({ page }) => {
  const stops = await openConsentPage(page);

  await tabThrough(page, stops);
});

test("the page after a refused trip moved no focus", async ({ page }) => {
  const stops = await openForKeyboard(page, signInPath, signInStops);

  await continueWithGoogleAs(page, { email: newAddress(), verified: false });

  await expect(page.getByRole("main").getByText(googleResultTexts.emailNotVerified, { exact: true })).toBeVisible();
  await expect(page).toHaveURL(`${appOrigin()}${signInPath}`);
  await expectHeader(page, signInStops);
  await expectNoFocusMoved(page, stops);
});

test("Enter in the password field adds the password, and focus goes to the heading of the section", async ({
  page,
}) => {
  const additions = requestsTo(page, setPasswordRoute);
  const removals = requestsTo(page, removePasswordRoute);
  const group = wayInGroup(page, "password");
  await signUpWithGoogle(page, newAddress());
  const stops = await openAccountForKeyboard(page, accountStops.googleOnly);
  await tabThrough(page, stopsThrough(stops, newPasswordField));
  await page.keyboard.type(testPassword);

  await page.keyboard.press("Enter");

  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText(waysInSection.passwordAdded);
  await expectFocusOn(page, waysInTitle);
  await expect(waysInHeading(page)).toBeFocused();

  await page.keyboard.press("Enter");

  expect(await sessionStateOf(page)).toBe("SignedIn");
  expect(additions).toEqual(["POST"]);
  expect(removals).toEqual([]);
  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expectFocusOn(page, waysInTitle);
});

test("the unavailable button takes focus by Tab, and Enter on it sends nothing", async ({ page }) => {
  const removals = requestsTo(page, removePasswordRoute);
  const group = wayInGroup(page, "password");
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  const stops = await openAccountForKeyboard(page, accountStops.passwordOnly);

  await tabThrough(page, stopsThrough(stops, removePasswordButton));

  await expect(group.getByText(waysInSection.passwordOnly, { exact: true })).toBeVisible();

  await page.keyboard.press("Enter");

  expect(await sessionStateOf(page)).toBe("SignedIn");
  expect(removals).toEqual([]);
  await expectFocusOn(page, removePasswordButton);
  await expect(group.getByText(waysInSection.passwordSet, { exact: true })).toBeVisible();
  await expect(group.getByText(waysInSection.passwordOnly, { exact: true })).toBeVisible();
});

test("the tab order of the account page follows the rows", async ({ page }) => {
  await signUpWithGoogle(page, newAddress());
  await tabThrough(page, await openAccountForKeyboard(page, accountStops.googleOnly));

  await addPassword(page, testPassword);

  await tabThrough(page, await openAccountForKeyboard(page, accountStops.both));
});

test("focus goes to the heading after Google is disconnected", async ({ page }) => {
  const unlinks = requestsTo(page, unlinkRoute);
  const group = wayInGroup(page, "google");
  const address = newAddress();
  await signUpWithGoogle(page, address);
  await goToAccount(page, address);
  await addPassword(page, testPassword);
  const stops = await openAccountForKeyboard(page, accountStops.both);
  const starts = requestsTo(page, googleStartRoute);
  await tabThrough(page, stopsThrough(stops, disconnectButton));

  await page.keyboard.press("Enter");

  await expect(group.getByText(waysInSection.googleNotConnected, { exact: true })).toBeVisible();
  await expect(group.getByRole("status")).toHaveText(waysInSection.googleDisconnected);
  await expectFocusOn(page, waysInTitle);

  await page.keyboard.press("Enter");

  expect(await sessionStateOf(page)).toBe("SignedIn");
  expect(unlinks).toEqual(["POST"]);
  expect(starts).toEqual([]);
  await expectFocusOn(page, waysInTitle);
});

test("the page after a connect moved no focus", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  const stops = await openAccountForKeyboard(page, accountStops.passwordOnly);

  await connectGoogle(page, { email: newAddress() });

  await expectAccountPage(page, address);
  await expect(wayInGroup(page, "google").getByRole("status")).toHaveText(connectResultTexts.connected);
  await expectHeader(page, accountStops.both);
  await expectNoFocusMoved(page, stops);
});

test("the sign-in page with a result does not scroll sideways at 320 px, in English and in Spanish", async ({
  page,
}) => {
  const address = await makeVerifiedAccount(page);
  await page.goto(signInPath);
  await continueWithGoogleAs(page, { email: address });
  await expect(page.getByRole("main").getByText(googleResultTexts.accountExists, { exact: true })).toBeVisible();

  await expectFitsNarrowWindow(page, [spanish.accountExists, spanish.continueWithGoogle]);
});

test("the sign-up page does not scroll sideways at 320 px, in English and in Spanish", async ({ page }) => {
  await page.goto(signUpPath);
  await expectHeader(page, signUpStops);

  await expectFitsNarrowWindow(page, [spanish.createAccount, spanish.continueWithGoogle]);
});

test("the consent page does not scroll sideways at 320 px, in English and in Spanish", async ({ page }) => {
  await openConsentPage(page);

  await expectFitsNarrowWindow(page, [spanish.consentTitle, spanish.createAccount]);
});

test("the account page does not scroll sideways at 320 px, in English and in Spanish", async ({ page }) => {
  await signUpWithGoogle(page, newAddress());
  await openAccountForKeyboard(page, accountStops.googleOnly);

  await expectFitsNarrowWindow(page, [
    spanish.waysInTitle,
    spanish.addPassword,
    spanish.disconnectGoogle,
    spanish.googleOnly,
  ]);
});

test("the account page of a password account does not scroll sideways at 320 px, before and after a connect", async ({
  page,
}) => {
  const address = await makeVerifiedAccount(page);
  await signIn(page, address, testPassword);
  await openAccountForKeyboard(page, accountStops.passwordOnly);
  await expectFitsNarrowWindow(page, [spanish.removePassword, spanish.passwordOnly, spanish.connectGoogle]);
  await page.getByRole("combobox", { name: "Idioma", exact: true }).selectOption({ label: "English" });

  await connectGoogle(page, { email: newAddress() });

  await expect(wayInGroup(page, "google").getByRole("status")).toHaveText(connectResultTexts.connected);
  await expectHeader(page, accountStops.both);
  await expectFitsNarrowWindow(page, [spanish.removePassword, spanish.disconnectGoogle, spanish.connected]);
});
