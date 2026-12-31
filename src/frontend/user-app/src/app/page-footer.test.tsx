import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
} from "@tanstack/react-router";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render, renderHook } from "vitest-browser-react";
import { I18nProvider, languages, setLanguage, useTranslation } from "@/shared/i18n";
import { PageFooter } from "./page-footer";

const termsAddress = "/terms";
const privacyAddress = "/privacy";

const narrowWidth = 320;
const gutter = 24;

/**
 * A point of the footer's own padding, where the pointer is over no link, so no link has the hover color.
 */
const footerCorner = { x: 2, y: 2 };

const blue = "rgb(11, 98, 196)";
const line = "rgb(225, 228, 233)";
const noBackground = "rgba(0, 0, 0, 0)";

/**
 * Reads the titles of the two documents through the hook the footer reads them with, so a test copies no sentence
 * of the translation files.
 *
 * @returns The titles of the terms page and of the privacy page in the active language, in that order.
 */
const readTitles = async (): Promise<readonly [string, string]> => {
  const { result, unmount } = await renderHook(() => useTranslation("legal"), { wrapper: I18nProvider });
  const titles = [result.current.t("terms.title"), result.current.t("privacy.title")] as const;
  await unmount();
  return titles;
};

/**
 * Renders the footer as the whole page of a router that has the start route and the two document routes, with no
 * query client, so the footer cannot read a session.
 *
 * @param address - The address the router opens.
 * @param boxWidth - The width in px of the box around the page; the window's width when absent.
 * @returns The render result, the router, the footer element and its links.
 */
const renderFooterAt = async (address: string, boxWidth?: number) => {
  const rootRoute = createRootRoute({ component: PageFooter });
  const router = createRouter({
    routeTree: rootRoute.addChildren([
      createRoute({ getParentRoute: () => rootRoute, path: "/" }),
      createRoute({ getParentRoute: () => rootRoute, path: termsAddress }),
      createRoute({ getParentRoute: () => rootRoute, path: privacyAddress }),
    ]),
    history: createMemoryHistory({ initialEntries: [address] }),
  });
  const screen = await render(
    <I18nProvider>
      <div style={{ width: boxWidth }}>
        <RouterProvider router={router} />
      </div>
    </I18nProvider>,
  );
  const footers = screen.getByRole("contentinfo");
  await expect.poll(() => footers.elements()).toHaveLength(1);
  const [footer = screen.container] = footers.elements();
  return { screen, router, footer, links: [...footer.querySelectorAll("a")] };
};

const boxOf = (element: Element | undefined): DOMRect => (element ?? document.body).getBoundingClientRect();

const currentMarksOf = (links: readonly Element[]): (string | null)[] =>
  links.map((link) => link.getAttribute("aria-current"));

const isOnOneLine = (link: Element): boolean =>
  boxOf(link).height < 1.5 * Number.parseFloat(getComputedStyle(link).lineHeight);

test("the footer is the contentinfo landmark with two links", async () => {
  const { footer, links } = await renderFooterAt("/");

  expect(links).toHaveLength(2);
  expect(footer.tagName).toBe("FOOTER");
  expect(links.map((link) => link.textContent)).toEqual(await readTitles());
  expect(links.map((link) => link.getAttribute("href"))).toEqual([termsAddress, privacyAddress]);
  for (const title of await readTitles()) {
    await expect.element(page.getByRole("contentinfo").getByRole("link", { name: title, exact: true })).toBeVisible();
  }
});

test("the footer has no heading and no navigation element", async () => {
  const { footer, links } = await renderFooterAt("/");

  expect(links).toHaveLength(2);
  expect(footer.querySelector("h1, h2, h3, h4, h5, h6, nav, [role='heading'], [role='navigation']")).toBeNull();
  expect(footer.textContent).toBe((await readTitles()).join(""));
});

test("a footer link opens in the same tab", async () => {
  const { router, links } = await renderFooterAt("/");
  const [termsLink] = links;

  expect(links).toHaveLength(2);
  expect(links.map((link) => [link.getAttribute("target"), link.getAttribute("rel")])).toEqual([
    [null, null],
    [null, null],
  ]);
  await userEvent.click(termsLink ?? document.body);
  await expect.poll(() => router.state.location.pathname).toBe(termsAddress);
});

test("the footer marks the open document", async () => {
  const cases = [
    { address: "/", marks: [null, null] },
    { address: termsAddress, marks: ["page", null] },
    { address: privacyAddress, marks: [null, "page"] },
  ];

  for (const { address, marks } of cases) {
    const { screen, links } = await renderFooterAt(address);
    const looks = links.map((link) => getComputedStyle(link));
    await userEvent.hover(page.getByRole("contentinfo"), { position: footerCorner });

    expect(links).toHaveLength(2);
    await expect.poll(() => currentMarksOf(links)).toEqual(marks);
    expect(looks.map((look) => [look.color, look.fontWeight, look.textDecorationLine])).toEqual([
      [blue, "400", "underline"],
      [blue, "400", "underline"],
    ]);
    await screen.unmount();
  }
});

test("the footer has no horizontal scroll bar at 320 px in Spanish", async () => {
  onTestFinished(async () => {
    window.localStorage.clear();
    await page.viewport(414, 896);
  });
  await page.viewport(narrowWidth, 700);
  const { links } = await renderFooterAt("/");

  expect(links).toHaveLength(2);
  for (const language of languages) {
    await setLanguage(language);
    const titles = await readTitles();
    await expect.poll(() => links.map((link) => link.textContent)).toEqual(titles);

    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowWidth);
    expect(links.map(isOnOneLine)).toEqual([true, true]);
    expect(Math.min(...links.map((link) => boxOf(link).left))).toBe(gutter);
    expect(Math.max(...links.map((link) => boxOf(link).right))).toBeLessThanOrEqual(narrowWidth - gutter);
  }
});

test("in a narrow box the second footer link wraps under the first with an 8 px row gap", async () => {
  const { links } = await renderFooterAt("/", 200);
  const [termsLink, privacyLink] = links;

  expect(links).toHaveLength(2);
  expect(links.map(isOnOneLine)).toEqual([true, true]);
  expect(boxOf(privacyLink).left).toBe(boxOf(termsLink).left);
  expect(boxOf(privacyLink).top - boxOf(termsLink).bottom).toBeCloseTo(8, 0);
});

test("the footer is a quiet row: a hairline above, no background, 13 px links 16 px apart", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  const { footer, links } = await renderFooterAt("/");
  const [termsLink, privacyLink] = links;
  const bar = getComputedStyle(footer);

  expect(links).toHaveLength(2);
  expect([bar.backgroundColor, bar.position]).toEqual([noBackground, "static"]);
  expect([bar.borderTopWidth, bar.borderTopStyle, bar.borderTopColor]).toEqual(["1px", "solid", line]);
  expect([bar.paddingTop, bar.paddingBottom, bar.paddingLeft, bar.paddingRight]).toEqual([
    "16px",
    "16px",
    "24px",
    "24px",
  ]);
  expect(links.map((link) => getComputedStyle(link).fontSize)).toEqual(["13px", "13px"]);
  expect(boxOf(termsLink).left).toBe(80);
  expect(boxOf(privacyLink).left - boxOf(termsLink).right).toBeCloseTo(16, 1);
  expect(boxOf(privacyLink).top).toBe(boxOf(termsLink).top);
});

test("the footer makes no request", async () => {
  const fetchSpy = vi.spyOn(window, "fetch");
  try {
    const { links } = await renderFooterAt("/");

    expect(links).toHaveLength(2);
    expect(fetchSpy).not.toHaveBeenCalled();
  } finally {
    fetchSpy.mockRestore();
  }
});
