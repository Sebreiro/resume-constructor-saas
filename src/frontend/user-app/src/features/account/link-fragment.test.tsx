import { useRouter } from "@tanstack/react-router";
import { useEffect, useState } from "react";
import { expect, test, vi } from "vitest";
import { renderScreen } from "@/shared/testing";
import { readLinkFragment, useLinkFragment } from "./link-fragment";

const accountId = "6f1c2a34-9b7e-4c1d-8a55-0e3f9d2b7c10";

/**
 * A token as a link of an e-mail carries it: letters, digits, hyphens and underscores.
 */
const token = "CfDJ8-Kx_3aQ-9_zT0-link_token";

const later = { accountId: "1d0e8c7b-52a4-4b9f-9a61-7c3e5f2a8d44", token: "CfDJ8-Zp_8mW-4_later_link_token" } as const;

const pagePath = "/reset-password";

const noLinkText = "no link";

const rerenderLabel = "Render again";

/**
 * The props of {@link LinkProbe}.
 */
interface LinkProbeProps {
  /** Called with the kind of every move of the router's history, as the history names it. */
  readonly onMove: (kind: string) => void;
}

/**
 * A page that uses the hook and shows what it gives. It listens to the router's history before the hook runs, so it
 * sees every move the hook makes, and it can be rendered again by its button.
 *
 * @param props - The listener of the history's moves.
 * @returns The values of the link as text, how many links came later, how often the page was rendered again, and the
 * button.
 */
const LinkProbe = ({ onMove }: LinkProbeProps) => {
  const router = useRouter();
  const [renders, setRenders] = useState(0);
  useEffect(
    () =>
      router.history.subscribe(({ action }) => {
        onMove(action.type);
      }),
    [router, onMove],
  );
  const { link, laterLinks } = useLinkFragment();

  return (
    <>
      <p>{link === undefined ? noLinkText : `id ${link.accountId} token ${link.token}`}</p>
      <p>{`later links ${String(laterLinks)}`}</p>
      <p>{`rendered again ${String(renders)} times`}</p>
      <button
        type="button"
        onClick={() => {
          setRenders((count) => count + 1);
        }}
      >
        {rerenderLabel}
      </button>
    </>
  );
};

/**
 * Renders the probe at the page's path with the given fragment.
 *
 * @param fragment - The fragment of the address, with its `#`, or an empty text.
 * @returns The page, the router, and the listener of the history's moves.
 */
const renderProbe = async (fragment: string) => {
  const onMove = vi.fn<LinkProbeProps["onMove"]>();
  const { screen, router } = await renderScreen(<LinkProbe onMove={onMove} />, { path: `${pagePath}${fragment}` });

  return { screen, router, onMove };
};

/**
 * Renders the probe as a link of an e-mail opens the page, and waits until the fragment has left the address.
 *
 * @returns The page, the router, and the listener of the history's moves.
 */
const renderProbeWithLink = async () => {
  const probe = await renderProbe(`#id=${accountId}&token=${token}`);

  await expect.poll(() => probe.router.state.location.hash).toBe("");

  return probe;
};

/**
 * Renders the probe again by its button and waits for the new render. Every effect of the render before it has run
 * by then, so a move the hook made is known to the listener of the history.
 *
 * @param screen - The page.
 * @returns A promise that settles when the page was rendered again.
 */
const renderAgain = async ({ screen }: Awaited<ReturnType<typeof renderProbe>>): Promise<void> => {
  await screen.getByRole("button", { name: rerenderLabel }).click();
  await expect.element(screen.getByText("rendered again 1 times", { exact: true })).toBeVisible();
};

test("a fragment with an id and a token gives both", () => {
  expect(readLinkFragment(`id=${accountId}&token=${token}`)).toEqual({ accountId, token });
  expect(readLinkFragment(`#id=${accountId}&token=${token}`)).toEqual({ accountId, token });
});

test.for([
  { name: "an empty fragment", fragment: "" },
  { name: "only an id", fragment: `id=${accountId}` },
  { name: "only a token", fragment: `token=${token}` },
  { name: "an empty id", fragment: `id=&token=${token}` },
  { name: "an empty token", fragment: `id=${accountId}&token=` },
  { name: "another text", fragment: "section-2" },
  { name: "other names", fragment: `account=${accountId}&key=${token}` },
] as const)("a fragment gives nothing: $name", ({ fragment }) => {
  expect(readLinkFragment(fragment)).toBeUndefined();
  expect(readLinkFragment(`#${fragment}`)).toBeUndefined();
});

test("the order of the two parts does not matter", () => {
  expect(readLinkFragment(`token=${token}&id=${accountId}`)).toEqual({ accountId, token });
});

test("a value keeps an equals sign, and a part with another name is left out", () => {
  expect(readLinkFragment(`id=${accountId}&next=/account&token=${token}==`)).toEqual({
    accountId,
    token: `${token}==`,
  });
});

test("the hook gives the values and the address bar has no fragment afterwards", async () => {
  const { screen, router } = await renderProbeWithLink();

  await expect.element(screen.getByText(`id ${accountId} token ${token}`, { exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe(pagePath);
  expect(router.state.location.href).toBe(pagePath);
  expect(router.history.location.href).toBe(pagePath);
});

test("the hook keeps the values after the fragment is gone", async () => {
  const probe = await renderProbeWithLink();

  await renderAgain(probe);

  await expect.element(probe.screen.getByText(`id ${accountId} token ${token}`, { exact: true })).toBeVisible();
});

test("the removal replaces the history entry", async () => {
  const { router, onMove } = await renderProbeWithLink();

  expect(onMove.mock.calls).toEqual([["REPLACE"]]);
  expect(router.history.length).toBe(1);

  router.history.back();

  await expect.poll(() => onMove.mock.calls.at(-1)).toEqual(["BACK"]);
  expect(router.history.location.href).toBe(pagePath);
  expect(router.state.location.hash).toBe("");
});

test("with no fragment the hook gives nothing and moves nothing", async () => {
  const probe = await renderProbe("");
  const { screen, router, onMove } = probe;

  await expect.element(screen.getByText(noLinkText, { exact: true })).toBeVisible();
  await renderAgain(probe);

  expect(onMove).not.toHaveBeenCalled();
  expect(router.state.location.href).toBe(pagePath);
  expect(router.history.length).toBe(1);
});

test("a fragment that is no link is removed too, and gives nothing", async () => {
  const { screen, router, onMove } = await renderProbe(`#token=${token}`);

  await expect.poll(() => router.state.location.hash).toBe("");

  await expect.element(screen.getByText(noLinkText, { exact: true })).toBeVisible();
  expect(router.history.location.href).toBe(pagePath);
  expect(onMove.mock.calls).toEqual([["REPLACE"]]);
});

test.for([
  { name: "another link", link: later },
  { name: "the same link again", link: { accountId, token } },
] as const)("a link that arrives later is the link of the page from then on: $name", async ({ link }) => {
  const { screen, router, onMove } = await renderProbeWithLink();

  await router.navigate({ to: ".", hash: `id=${link.accountId}&token=${link.token}` });

  await expect.element(screen.getByText("later links 1", { exact: true })).toBeVisible();
  await expect.element(screen.getByText(`id ${link.accountId} token ${link.token}`, { exact: true })).toBeVisible();
  await expect.poll(() => router.history.location.href).toBe(pagePath);
  expect(onMove.mock.calls).toEqual([["REPLACE"], ["PUSH"], ["REPLACE"]]);
  expect(router.history.length).toBe(2);
});

test("a later fragment that is no link is removed, and the page keeps the link it has", async () => {
  const { screen, router, onMove } = await renderProbeWithLink();

  await router.navigate({ to: ".", hash: `token=${later.token}` });

  await expect.poll(() => onMove.mock.calls).toEqual([["REPLACE"], ["PUSH"], ["REPLACE"]]);
  await expect.element(screen.getByText(`id ${accountId} token ${token}`, { exact: true })).toBeVisible();
  await expect.element(screen.getByText("later links 0", { exact: true })).toBeVisible();
  expect(router.history.location.href).toBe(pagePath);
});

test("the hook puts no value of the link into the browser's storage", async () => {
  await renderProbeWithLink();

  const stored = [window.localStorage, window.sessionStorage].flatMap((storage) =>
    Object.entries(storage).flatMap(([name, value]) => [name, String(value)]),
  );

  expect(stored.filter((text) => text.includes(token) || text.includes(accountId))).toEqual([]);
});
