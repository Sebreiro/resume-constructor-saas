import { createMemoryHistory } from "@tanstack/react-router";
import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render, renderHook } from "vitest-browser-react";
import { applyAccountMock, applyMockScenario, applyResumesMock, mockResumes } from "@/api";
import { I18nProvider, setLanguage, useTranslation } from "@/shared/i18n";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

const productName = "Resume Constructor";

const bothLanguages = [
  { language: "en", title: "One library, many resumes", selectName: "Language" },
  { language: "es", title: "Una biblioteca, muchos currículums", selectName: "Idioma" },
] as const;

const [english, spanish] = bothLanguages;

/**
 * Renders the app at an address with an empty query cache. The cache is the app's one query client, so it is emptied
 * here, after the test before this one is unmounted: emptied in a hook after that test, its screen is still mounted,
 * asks again and fills the cache with an answer this test would start with.
 *
 * The router is the app's one router too. It reads the address by itself only the first time it is mounted in a test
 * file; mounted again, it keeps the page it showed last. So a later render at another address tells the router to
 * load the address it was given.
 *
 * @param address - The address the router opens.
 * @returns The render result and the locator of the `main` landmark.
 */
const renderShellAt = async (address: string) => {
  queryClient.clear();
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: [address] }) });

  const screen = await render(<App />);
  if (router.state.location.href !== address) {
    await router.load();
  }
  const main = screen.getByRole("main");
  await expect.element(main).toBeVisible();

  return { screen, main };
};

/**
 * Renders the app at `/`, as {@link renderShellAt} does.
 *
 * @returns The locator of the `main` landmark.
 */
const renderShellAtRoot = async () => (await renderShellAt("/")).main;

const measureChildrenOf = (main: Element) => {
  const mainBox = main.getBoundingClientRect();

  return [...main.children].map((child) => {
    const box = child.getBoundingClientRect();

    return { top: box.top - mainBox.top, left: box.left, width: box.width };
  });
};

/**
 * Finds the parts of the page header: the banner landmark, the product name in it and the language select.
 *
 * @param selectName - The label of the select in the active language.
 * @returns The locators of the three parts.
 */
const headerParts = (selectName: string = english.selectName) => {
  const banner = page.getByRole("banner");

  return {
    banner,
    name: banner.getByText(productName, { exact: true }),
    select: banner.getByRole("combobox", { name: selectName, exact: true }),
  };
};

const leftOf = (element: Element): number => element.getBoundingClientRect().left;

test("the start screen renders at the root route inside the main landmark", async () => {
  const main = await renderShellAtRoot();

  await expect.element(main.getByRole("heading", { level: 1, name: english.title })).toBeVisible();
  expect(page.getByRole("heading").elements()).toHaveLength(1);
});

test("the app shell keeps the 16 px top offset and the 24 px gutter in a narrow window", async () => {
  const main = await renderShellAtRoot();

  expect(getComputedStyle(document.body).margin).toBe("0px");
  expect(measureChildrenOf(main.element())).toEqual([{ top: 16, left: 24, width: innerWidth - 48 }]);
});

test("the app shell centres the 1120 px page box and keeps the 24 px gutter below 1168 px", async () => {
  onTestFinished(() => page.viewport(414, 896));
  const main = await renderShellAtRoot();

  for (const [width, left, contentWidth] of [
    [1024, 24, 976],
    [1280, 80, 1120],
    [1440, 160, 1120],
  ] as const) {
    await page.viewport(width, 900);

    expect(main.element().getBoundingClientRect().width).toBe(width);
    expect(measureChildrenOf(main.element())).toEqual([{ top: 16, left, width: contentWidth }]);
  }
});

test("a banner above main holds the product name and the language select while the status is pending", async () => {
  await applyMockScenario("loading");
  const main = await renderShellAtRoot();
  const { banner, name, select } = headerParts();

  await expect.element(name).toBeVisible();
  await expect.element(select).toBeVisible();
  await expect.element(main.getByRole("status")).toHaveTextContent("Checking the service…");
  expect(banner.element().tagName).toBe("HEADER");
  expect(banner.element().nextElementSibling).toBe(main.element());
  expect(banner.element().getBoundingClientRect().bottom).toBeLessThanOrEqual(
    main.element().getBoundingClientRect().top,
  );
  expect(banner.element().querySelector("h1, h2, h3, h4, h5, h6")).toBeNull();
  expect([name.element().tagName, name.element().getAttribute("href")]).toEqual(["A", "/"]);
});

test("the header is a quiet bar: full width, not sticky, with the product name in 15 px bold on one line", async () => {
  await renderShellAtRoot();
  const { banner, name } = headerParts();
  await expect.element(name).toBeVisible();
  const bar = getComputedStyle(banner.element());
  const text = getComputedStyle(name.element());

  expect(banner.element().getBoundingClientRect().width).toBe(innerWidth);
  expect([bar.position, bar.backgroundColor]).toEqual(["static", "rgb(255, 255, 255)"]);
  expect([bar.borderBottomWidth, bar.borderBottomColor]).toEqual(["1px", "rgb(225, 228, 233)"]);
  expect([text.fontSize, text.fontWeight, text.color]).toEqual(["15px", "700", "rgb(15, 20, 25)"]);
  expect(text.whiteSpace).toBe("nowrap");
});

test("choosing Español in the header changes the screen title and the select label at once", async () => {
  const main = await renderShellAtRoot();
  const address = window.location.href;
  await expect.element(main.getByRole("heading", { level: 1, name: english.title })).toBeVisible();

  await userEvent.selectOptions(headerParts().select, spanish.language);

  await expect.element(main.getByRole("heading", { level: 1, name: spanish.title })).toBeVisible();
  await expect.element(headerParts(spanish.selectName).select).toHaveValue(spanish.language);
  await expect.element(headerParts(spanish.selectName).name).toBeVisible();
  expect(document.documentElement.lang).toBe(spanish.language);
  expect([window.location.href, router.state.location.href]).toEqual([address, "/"]);
});

test("at 320 px the header with no account items wraps in both languages, with no scroll", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(320, 700);
  await applyAccountMock({ session: "loading" });
  await renderShellAtRoot();
  const selectWidths: number[] = [];

  for (const { language, selectName } of bothLanguages) {
    await setLanguage(language);
    const { name, select } = headerParts(selectName);
    await expect.element(select).toBeVisible();
    const nameBox = name.element().getBoundingClientRect();
    const switcherBox = (select.element().parentElement ?? select.element()).getBoundingClientRect();
    selectWidths.push(select.element().getBoundingClientRect().width);

    expect(nameBox.height).toBeLessThan(1.5 * Number.parseFloat(getComputedStyle(name.element()).lineHeight));
    expect(switcherBox.top - nameBox.bottom).toBeCloseTo(8, 1);
    expect([nameBox.left, switcherBox.left]).toEqual([24, 24]);
    expect(switcherBox.right).toBeLessThanOrEqual(320 - 24);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
  }

  expect(selectWidths[1]).toBe(selectWidths[0]);
});

test("at 1280 px the product name lines up with the screen title and the select ends the row", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  const main = await renderShellAtRoot();
  const { name, select } = headerParts();
  const title = main.getByRole("heading", { level: 1, name: english.title });
  await expect.element(title).toBeVisible();
  const nameBox = name.element().getBoundingClientRect();
  const selectBox = select.element().getBoundingClientRect();

  expect([leftOf(name.element()), leftOf(title.element())]).toEqual([80, 80]);
  expect(selectBox.right).toBe(1200);
  expect(selectBox.top).toBeLessThan(nameBox.bottom);
  expect(selectBox.bottom).toBeGreaterThan(nameBox.top);
});

test("the footer is on the start screen, on a document page and on the not-found screen", async () => {
  for (const address of ["/", "/terms", "/no-such-page"]) {
    const { screen, main } = await renderShellAt(address);
    const footer = screen.getByRole("contentinfo");
    await expect.element(footer).toBeVisible();
    const footerBox = footer.element().getBoundingClientRect();
    const mainBox = main.element().getBoundingClientRect();
    const contentBox = (main.element().firstElementChild ?? main.element()).getBoundingClientRect();

    expect(main.element().nextElementSibling).toBe(footer.element());
    expect(footer.element().nextElementSibling).toBeNull();
    expect([...footer.element().querySelectorAll("a")].map((link) => link.getAttribute("href"))).toEqual([
      "/terms",
      "/privacy",
    ]);
    expect(footerBox.top - mainBox.bottom).toBeCloseTo(32, 1);
    expect(footerBox.top - contentBox.bottom).toBeCloseTo(48, 1);
    expect([footerBox.left, footerBox.width]).toEqual([0, innerWidth]);
    expect(getComputedStyle(footer.element()).position).toBe("static");
    await screen.unmount();
  }
});

test("a footer link opens the document", async () => {
  const { screen, main } = await renderShellAt("/");
  const { result } = await renderHook(() => useTranslation("legal"), { wrapper: I18nProvider });
  const termsTitle = result.current.t("terms.title");
  const termsLink = screen.getByRole("contentinfo").getByRole("link", { name: termsTitle, exact: true });

  await userEvent.click(termsLink);

  await expect.element(main.getByRole("heading", { level: 1, name: termsTitle, exact: true })).toBeVisible();
  await expect.element(termsLink).toHaveAttribute("aria-current", "page");
  expect(router.state.location.pathname).toBe("/terms");
  expect(page.getByRole("heading", { level: 1 }).elements()).toHaveLength(1);
});

/**
 * The fragment of a link of an e-mail, which the reset page and the verification page are opened with.
 */
const linkFragment = "#id=0d5b8a71-3c2e-4f90-b6a4-7e1f2c9d8a03&token=a-token-of-the-link";

test.for([
  { address: "/sign-up", path: "/sign-up", title: "Create your account" },
  { address: "/sign-in", path: "/sign-in", title: "Sign in" },
  { address: "/forgot-password", path: "/forgot-password", title: "Forgot your password?" },
  { address: `/reset-password${linkFragment}`, path: "/reset-password", title: "Set a new password" },
  { address: `/verify-email${linkFragment}`, path: "/verify-email", title: "E-mail verification" },
  { address: "/account", path: "/account", title: "Your account" },
] as const)("the address $path shows its account page", async ({ address, path, title }) => {
  if (path === "/account") {
    await applyAccountMock({ session: "signed-in" });
  }
  const { main } = await renderShellAt(address);

  await expect.element(main.getByRole("heading", { level: 1, name: title, exact: true })).toBeVisible();
  expect(page.getByRole("heading", { level: 1 }).elements()).toHaveLength(1);
  expect(router.state.location.pathname).toBe(path);
});

const firstResume = "0d5b8a71-3c2e-4f90-b6a4-7e1f2c9d8a03";

const secondResume = "5f2c6e19-8a47-4d3b-9c50-1b7d0e6a4f28";

test.for([
  {
    address: "/resumes",
    title: "Your resumes",
    content: [
      "Your experience stays whole in your library. A resume is a selection from it.",
      "Your library is empty, so a resume has nothing to show yet. Enter your experience there first.",
      "Go to your library",
      "New resume",
    ],
    links: [["/library", null]],
  },
])("the address $address shows its page of the resumes", async ({ address, title, content, links }) => {
  await applyAccountMock({ session: "signed-in" });
  const { main } = await renderShellAt(address);

  await expect.element(main.getByRole("heading", { level: 1, name: title, exact: true })).toBeVisible();
  await expect.poll(() => main.element().textContent).toBe([title, ...content].join(""));
  expect(
    [...main.element().querySelectorAll("a")].map((link) => [
      link.getAttribute("href"),
      link.getAttribute("aria-current"),
    ]),
  ).toEqual(links);
  expect(router.state.location.pathname).toBe(address);
});

/**
 * Signs a user in who has both resumes.
 */
const signInWithResumes = async (): Promise<void> => {
  await applyAccountMock({ session: "signed-in" });
  await applyResumesMock({ resumes: [firstResume, secondResume].map((id) => ({ ...mockResumes[1], id })) });
};

test("the address of a resume shows its page, and neither link counts as the page that is open", async () => {
  await signInWithResumes();
  const { main } = await renderShellAt(`/resumes/${firstResume}`);

  await expect.element(main.getByRole("heading", { level: 1, name: mockResumes[1].name, exact: true })).toBeVisible();
  await expect.element(main.getByRole("region", { name: "Choose items", exact: true })).toBeVisible();
  for (const name of ["Back to your resumes", "Edit your library"]) {
    await expect.element(main.getByRole("link", { name, exact: true }).first()).not.toHaveAttribute("aria-current");
  }
  expect(router.state.location.pathname).toBe(`/resumes/${firstResume}`);
});

test("a move from one resume to another makes the screen anew, and a move on the page of one does not", async () => {
  await signInWithResumes();
  const { main } = await renderShellAt(`/resumes/${firstResume}`);
  const screenNow = () => main.element().querySelector("[data-resume-id]");
  const namedResume = () => screenNow()?.getAttribute("data-resume-id");
  await expect.poll(namedResume).toBe(firstResume);
  const screens = new Set([screenNow()]);

  for (const resumeId of [secondResume, firstResume]) {
    await router.navigate({ to: "/resumes/$resumeId", params: { resumeId } });
    await expect.poll(namedResume).toBe(resumeId);
    screens.add(screenNow());
  }
  await router.navigate({ to: "/resumes/$resumeId", params: { resumeId: firstResume }, hash: "experience" });
  await expect.poll(() => router.state.location.hash).toBe("experience");
  screens.add(screenNow());

  expect(screens.size).toBe(3);
});

test("an address with no page still shows the not-found screen", async () => {
  const { main } = await renderShellAt("/sign-up/no-such-page");

  await expect.element(main.getByRole("heading", { level: 1, name: "Page not found", exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe("/sign-up/no-such-page");
});
