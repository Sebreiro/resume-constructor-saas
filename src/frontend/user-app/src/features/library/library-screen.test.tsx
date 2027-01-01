import { focusManager } from "@tanstack/react-query";
import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryQueryOptions,
  mockEmptyLibrary,
  mockFilledLibrary,
  libraryReads,
} from "@/api";
import type { LibraryMockAnswer } from "@/api";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { LibraryScreen } from "./library-screen";

const titleText = "Your library";

const sentence =
  "Enter your experience here once. Each item has its own Save button, and nothing is saved before you press it.";

const emptyTexts = {
  profile: "No name yet. Your name and your location stand at the top of every resume.",
  contacts: "No contacts yet. Add an e-mail address, a phone number or a link.",
  work: "No jobs yet. Add a job with its first role, and then the bullets that say what you did.",
} as const;

/**
 * The headings of a loaded library, with their levels, in the order of the page.
 */
const headings = [
  ["H2", "Profile"],
  ["H3", "Contacts"],
  ["H2", "Work experience"],
];

/**
 * Renders the library page of a signed-in user and gives a test its parts.
 *
 * @param library - What the route of the library answers; an empty library when absent.
 * @returns The page, the router, the query client, and the readers of the headings under the title and of the texts
 * of the page.
 */
const renderLibrary = async (library: LibraryMockAnswer = "empty") => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library });
  const rendered = await renderScreen(<LibraryScreen />, { path: "/library" });
  const { container } = rendered.screen;

  return {
    ...rendered,
    title: page.getByRole("heading", { level: 1, name: titleText, exact: true }),
    headingsNow: () =>
      [...container.querySelectorAll("h2, h3")].map(({ tagName, textContent }) => [tagName, textContent]),
    paragraphs: () => [...container.querySelectorAll("section p:not(:empty)")].map(({ textContent }) => textContent),
  };
};

test("shows the title, the sentence and the three headings with their empty texts", async () => {
  const { title, headingsNow, paragraphs } = await renderLibrary();

  await expect.element(title).toBeVisible();
  await expect.poll(headingsNow).toEqual(headings);
  expect(paragraphs()).toEqual([sentence, emptyTexts.profile, emptyTexts.contacts, emptyTexts.work]);
  const profile = page.getByRole("region", { name: "Profile", exact: true });
  await expect.element(profile.getByRole("region", { name: "Contacts", exact: true })).toBeVisible();
  await expect.element(page.getByRole("region", { name: "Work experience", exact: true })).toBeVisible();
});

test("an empty text leaves when its own list has an item", async () => {
  const { headingsNow, paragraphs } = await renderLibrary({ ...mockFilledLibrary, contacts: [] });

  await expect.poll(headingsNow).toEqual(headings);

  expect(paragraphs()).toEqual([sentence, emptyTexts.contacts]);
});

test("another library gets parts of its own, and the same one keeps its parts", async () => {
  const { queryClient, headingsNow } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(headings);
  const { queryKey } = libraryQueryOptions();
  const first = page.getByText("Profile", { exact: true }).element();

  queryClient.setQueryData(queryKey, { ...mockFilledLibrary, libraryId: mockEmptyLibrary.libraryId });
  await expect.element(page.getByText(emptyTexts.profile, { exact: true })).not.toBeInTheDocument();
  expect(first.isConnected).toBe(true);
  queryClient.setQueryData(queryKey, { ...mockEmptyLibrary, libraryId: "01980000-0000-7000-8000-0000000000ff" });
  await expect.element(page.getByText(emptyTexts.profile, { exact: true })).toBeVisible();

  expect(first.isConnected).toBe(false);
});

test("stands on the spacing of the page: 8, 32, 16, 24 and 48 pixels", async () => {
  const { title, headingsNow } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(headings);
  const boxOf = (text: string): DOMRect => page.getByText(text, { exact: true }).element().getBoundingClientRect();
  const gaps = [
    boxOf(sentence).top - title.element().getBoundingClientRect().bottom,
    boxOf("Profile").top - boxOf(sentence).bottom,
    boxOf(emptyTexts.profile).top - boxOf("Profile").bottom,
    boxOf("Add your profile").top - boxOf(emptyTexts.profile).bottom,
    boxOf("Contacts").top - boxOf("Add your profile").bottom,
    boxOf("Work experience").top - boxOf(emptyTexts.contacts).bottom,
  ];

  expect(gaps.map(Math.round)).toEqual([8, 32, 16, 16, 24, 48]);
});

test("each heading can take focus, is as wide as its text and is no stop of the Tab key", async () => {
  const { headingsNow, screen } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(headings);
  const found = [...screen.container.querySelectorAll<HTMLElement>("h2, h3")];

  const focused = found.map((heading) => {
    heading.focus();
    const range = document.createRange();
    range.selectNodeContents(heading);
    const isNarrow = heading.getBoundingClientRect().width - range.getBoundingClientRect().width < 1;
    return { hasFocus: document.activeElement === heading, tabIndex: heading.tabIndex, isNarrow };
  });

  expect(focused).toEqual(found.map(() => ({ hasFocus: true, tabIndex: -1, isNarrow: true })));
});

test("asks once when it opens and again on the next visit, and shows nothing of the first answer", async () => {
  const { router, title, headingsNow, paragraphs } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(headings);
  await waitForArrival();
  expect(libraryReads()).toBe(1);

  await router.navigate({ to: "/terms" });
  await expect.element(title).not.toBeInTheDocument();
  await applyLibraryMock({ library: "loading" });
  await router.navigate({ to: "/library" });

  await expect.poll(libraryReads).toBe(2);
  await expect.element(title).toBeVisible();
  expect(headingsNow()).toEqual([]);
  expect(Object.values(emptyTexts).filter((text) => paragraphs().includes(text))).toEqual([]);
});

test("does not ask again when the window gets focus", async () => {
  onTestFinished(() => {
    focusManager.setFocused(undefined);
  });
  const { headingsNow } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(headings);

  focusManager.setFocused(false);
  focusManager.setFocused(true);
  await waitForArrival();

  expect(libraryReads()).toBe(1);
});
