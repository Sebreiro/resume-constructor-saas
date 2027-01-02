import { focusManager, onlineManager } from "@tanstack/react-query";
import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import type { Locator } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryQueryOptions,
  mockEmptyLibrary,
  mockFilledLibrary,
  libraryReads,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "@/api";
import type { LibraryMockAnswer, LibraryOperationName, LibraryResponseDto } from "@/api";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { LibraryScreen } from "./library-screen";
import { heading, headingsIn, libraryWith, resizePage, sectionHeadings, sectionLists } from "./library-test-page";

const titleText = "Your library";

const sentence =
  "Enter your experience here once. Each item has its own Save button, and nothing is saved before you press it.";

const emptyTexts = {
  profile: "No name yet. Your name and your location stand at the top of every resume.",
  contacts: "No contacts yet. Add an e-mail address, a phone number or a link.",
  summaries: "No summaries yet. A summary says in a few lines who you are; keep one for each kind of job you look for.",
  work: "No jobs yet. Add a job with its first role, and then the bullets that say what you did.",
  education: "No education yet. Add a degree, a diploma or a course of study.",
  skillGroups: "No skills yet. Make a group, such as Design tools, and then add the skills in it.",
  spokenLanguages: "No languages yet. Add each language you speak, with your level.",
  projects: "No projects yet. Add work you want to show that is not part of a job.",
  certifications: "No certifications yet. Add a certificate or a license, with its dates and its link if it has them.",
  customSections:
    "No sections of your own yet. Add one for anything else, such as volunteering, awards or publications.",
} as const;

/**
 * The lists whose items the page tells apart only by their empty texts.
 */
const newLists = [
  "summaries",
  "education",
  "skillGroups",
  "spokenLanguages",
  "projects",
  "certifications",
  "customSections",
] as const;

const savedText = "Your change is saved, but your library could not be loaded again. Try again.";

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
    headingsNow: () => headingsIn(container),
    paragraphs: () =>
      [...container.querySelectorAll("section p:not(:empty, [role='group'] *, li *)")].map(
        ({ textContent }) => textContent,
      ),
  };
};

test("shows the title, the sentence and every heading with its empty text", async () => {
  const { title, headingsNow, paragraphs } = await renderLibrary();

  await expect.element(title).toBeVisible();
  await expect.poll(headingsNow).toEqual(sectionHeadings.en);
  expect(paragraphs()).toEqual([sentence, ...Object.values(emptyTexts)]);
  const profile = page.getByRole("region", { name: "Profile", exact: true });
  await expect.element(profile.getByRole("region", { name: "Contacts", exact: true })).toBeVisible();
  await expect.element(page.getByRole("region", { name: "Work experience", exact: true })).toBeVisible();
});

test("an empty text leaves when its own list has an item", async () => {
  const { headingsNow, paragraphs } = await renderLibrary({ ...mockFilledLibrary, contacts: [] });

  await expect.poll(headingsNow).toEqual(sectionHeadings.en);

  expect(paragraphs()).toEqual([sentence, emptyTexts.contacts]);
});

test.for(newLists)("an item in the list %s takes the empty text of its section away and no other one", async (list) => {
  const { headingsNow, paragraphs } = await renderLibrary(libraryWith({ [list]: sectionLists[list] }));

  await expect.poll(headingsNow).toEqual(sectionHeadings.en);

  expect(paragraphs()).toEqual([sentence, ...Object.values(emptyTexts).filter((text) => text !== emptyTexts[list])]);
});

test("another library gets parts of its own, and the same one keeps its parts", async () => {
  const { queryClient, headingsNow } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(sectionHeadings.en);
  const { queryKey } = libraryQueryOptions();
  const first = heading("Profile").element();

  queryClient.setQueryData(queryKey, { ...mockFilledLibrary, libraryId: mockEmptyLibrary.libraryId });
  await expect.element(page.getByText(emptyTexts.profile, { exact: true })).not.toBeInTheDocument();
  expect(first.isConnected).toBe(true);
  queryClient.setQueryData(queryKey, { ...mockEmptyLibrary, libraryId: "01980000-0000-7000-8000-0000000000ff" });
  await expect.element(page.getByText(emptyTexts.profile, { exact: true })).toBeVisible();

  expect(first.isConnected).toBe(false);
});

test("stands on the spacing of the page: 8, 16, 32, 24 and 48 pixels", async () => {
  const { title, headingsNow } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(sectionHeadings.en);
  const boxOf = (part: string | Locator): DOMRect =>
    (typeof part === "string" ? page.getByText(part, { exact: true }) : part).element().getBoundingClientRect();
  const links = page.getByRole("navigation", { name: "Sections of your library", exact: true });
  const gaps = [
    boxOf(sentence).top - title.element().getBoundingClientRect().bottom,
    boxOf(links).top - boxOf(sentence).bottom,
    boxOf(heading("Profile")).top - boxOf(links).bottom,
    boxOf(emptyTexts.profile).top - boxOf(heading("Profile")).bottom,
    boxOf("Add your profile").top - boxOf(emptyTexts.profile).bottom,
    boxOf("Contacts").top - boxOf("Add your profile").bottom,
    boxOf("Add a contact").top - boxOf(emptyTexts.contacts).bottom,
    boxOf(heading("Summaries")).top - boxOf("Add a contact").bottom,
  ];

  expect(gaps.map(Math.round)).toEqual([8, 16, 32, 16, 16, 24, 16, 48]);
});

test("the heading of a section is larger than every name inside the sections", async () => {
  const { headingsNow, screen } = await renderLibrary({ ...mockFilledLibrary, ...sectionLists });
  await expect.poll(headingsNow).toEqual(sectionHeadings.en);
  const looks = [...screen.container.querySelectorAll("section :is(h2, h3, h4)")].map((element) => {
    const { fontSize, fontWeight, lineHeight } = getComputedStyle(element);
    return [element.tagName, fontSize, fontWeight, lineHeight].join(" ");
  });

  expect([...new Set(looks)].toSorted()).toEqual(["H2 20px 700 28px", "H3 15px 700 23.25px", "H4 15px 700 23.25px"]);
});

test("each heading can take focus, is as wide as its text and is no stop of the Tab key", async () => {
  const { headingsNow, screen } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(sectionHeadings.en);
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

test("shows that the change is saved when it cannot be read again, and no old row", async () => {
  const { screen, title, paragraphs } = await renderLibrary(mockFilledLibrary);
  const alert = page.getByRole("alert");
  const tryAgain = page.getByRole("button", { name: "Try again", exact: true });
  const trace = page.getByText("Trace ID: 00-mock-trace-01", { exact: true });
  await page.getByRole("button", { name: "Edit Profile", exact: true }).click();
  await page.getByLabelText("Full name", { exact: true }).fill("Ada Lovelace");
  await applyLibraryMock({ library: "failed" });
  const alerts = new Set<string | undefined>();
  const observer = new MutationObserver(() => {
    alerts.add(screen.container.querySelector("[role='alert']")?.textContent);
  });
  observer.observe(screen.container, { childList: true, subtree: true });

  await page.getByRole("button", { name: "Save", exact: true }).click();

  await expect.element(alert).toHaveTextContent(savedText);
  await expect.element(trace).toBeVisible();
  await expect.element(title).toHaveFocus();
  expect(paragraphs()).toEqual([sentence, savedText, "Trace ID: 00-mock-trace-01"]);
  expect(screen.container.querySelectorAll("dd, form, h2")).toHaveLength(0);

  const first = alert.element();
  await tryAgain.click();
  await expect.poll(() => alert.elements().some((element) => element !== first)).toBe(true);
  await expect.element(alert).toHaveTextContent(savedText);
  observer.disconnect();
  expect([...alerts].filter((text) => text !== undefined)).toEqual([savedText]);

  await applyLibraryMock({ library: mockFilledLibrary });
  await tryAgain.click();
  await expect.element(title).toHaveFocus();
  await expect.element(alert).not.toBeInTheDocument();
  await expect.element(page.getByRole("button", { name: "Edit Profile", exact: true })).toBeVisible();
});

test("a failed read after Cancel of a contact that is gone shows the failure, with focus on the title", async () => {
  const { screen, title } = await renderLibrary(mockFilledLibrary);
  await page.getByRole("button", { name: "Edit E-mail ada@example.test", exact: true }).click();
  await page.getByLabelText("E-mail address", { exact: true }).fill("grace@example.test");
  await applyLibraryMock({ library: "failed", calls: { editContact: "NotFound" } });
  await page.getByRole("button", { name: "Save", exact: true }).click();
  await expect.element(page.getByText(/This is no longer in your library/u)).toBeVisible();

  await page.getByRole("button", { name: "Cancel", exact: true }).click();

  await expect.element(title).toHaveFocus();
  await expect.element(page.getByRole("alert")).toHaveTextContent("The server failed to answer. Try again.");
  expect(screen.container.querySelectorAll("form, h2, li")).toHaveLength(0);
});

test("a later load that fails without a change before it does not say that one is saved", async () => {
  const { queryClient } = await renderLibrary(mockFilledLibrary);
  const { queryKey } = libraryQueryOptions();
  await page.getByRole("button", { name: "Edit Profile", exact: true }).click();
  await page.getByLabelText("Full name", { exact: true }).fill("Ada Lovelace");
  await applyLibraryMock({ library: "failed" });
  await page.getByRole("button", { name: "Save", exact: true }).click();
  await expect.element(page.getByRole("alert")).toBeVisible();
  await applyLibraryMock({ library: mockFilledLibrary });
  await page.getByRole("button", { name: "Try again", exact: true }).click();
  await expect.element(page.getByRole("button", { name: "Edit Profile", exact: true })).toBeVisible();
  await applyLibraryMock({ library: "failed" });

  await queryClient.refetchQueries({ queryKey });

  await expect.element(page.getByRole("alert")).toHaveTextContent("The server failed to answer. Try again.");
});

test("asks once when it opens and again on the next visit, and shows nothing of the first answer", async () => {
  const { queryClient, router, title, headingsNow, paragraphs } = await renderLibrary();
  await expect.poll(headingsNow).toEqual(sectionHeadings.en);
  await waitForArrival();
  expect(libraryReads()).toBe(1);

  await router.navigate({ to: "/terms" });
  await expect.element(title).not.toBeInTheDocument();
  await expect.poll(() => queryClient.getQueryData(libraryQueryOptions().queryKey)).toBeUndefined();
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
  await expect.poll(headingsNow).toEqual(sectionHeadings.en);

  focusManager.setFocused(false);
  focusManager.setFocused(true);
  await waitForArrival();

  expect(libraryReads()).toBe(1);
});

const press = (name: string): Promise<void> => page.getByRole("button", { name, exact: true }).click();

const changes: readonly {
  change: string;
  operation: LibraryOperationName;
  open: string;
  field?: string;
  confirm: string;
}[] = [
  {
    change: "an edit",
    operation: "saveProfile",
    open: "Edit Profile",
    field: "Full name",
    confirm: "Save",
  },
  { change: "an add", operation: "addContact", open: "Add a contact", field: "E-mail address", confirm: "Save" },
  {
    change: "a delete",
    operation: "deleteContact",
    open: "Delete E-mail ada@example.test",
    confirm: "Delete the contact",
  },
];

/**
 * Lets every later read of the library fail. A read that is not sent at all, because the browser says that it has no
 * connection, is one of them; the connection is back when the test ends.
 */
const readEnds = [
  { end: "fails", stopReads: () => applyLibraryMock({ library: "failed" }) },
  {
    end: "waits for a connection",
    stopReads: async () => {
      await applyLibraryMock({ library: "offline" });
      onTestFinished(() => {
        onlineManager.setOnline(true);
      });
      onlineManager.setOnline(false);
    },
  },
] as const;

test.for(changes.flatMap((row) => readEnds.map((end) => ({ ...row, ...end }))))(
  "$change whose read $end says neither that it is done nor shows an old row",
  async ({ operation, open, field, confirm, stopReads }) => {
    const { screen, queryClient, title } = await renderLibrary(mockFilledLibrary);
    await applyLibraryMock({ calls: { [operation]: "loading" } });
    await press(open);
    if (field !== undefined) {
      await page.getByLabelText(field, { exact: true }).fill("grace@example.test");
    }
    await press(confirm);
    await expect.poll(() => sentLibraryRequests().length).toBe(1);
    await stopReads();

    releaseHeldLibraryRequests();

    await expect.element(title).toHaveFocus();
    expect(screen.container.querySelectorAll("form, h2, li, dd")).toHaveLength(0);
    expect(screen.container.querySelector("[role='status']")?.textContent).toBe("");
    onlineManager.setOnline(true);
    await applyLibraryMock({ library: mockEmptyLibrary });
    await queryClient.refetchQueries({ queryKey: libraryQueryOptions().queryKey });
    await expect.element(page.getByText(emptyTexts.contacts, { exact: true })).toBeVisible();
    expect(sentLibraryRequests()).toHaveLength(1);
  },
);

test.for(readEnds)("Cancel of a gone item whose read $end never shows the item again", async ({ stopReads }) => {
  const { queryClient } = await renderLibrary(mockFilledLibrary);
  const address = page.getByText("ada@example.test", { exact: true });
  await press("Edit E-mail ada@example.test");
  await page.getByLabelText("E-mail address", { exact: true }).fill("grace@example.test");
  await applyLibraryMock({ calls: { editContact: "NotFound" } });
  await press("Save");
  await expect.element(page.getByText(/This is no longer in your library/u)).toBeVisible();
  const left = { ...mockFilledLibrary, contacts: mockFilledLibrary.contacts.slice(1) };
  await stopReads();

  await press("Cancel");

  await waitForArrival();
  await expect.element(address).not.toBeInTheDocument();
  onlineManager.setOnline(true);
  await applyLibraryMock({ library: left });
  await queryClient.refetchQueries({ queryKey: libraryQueryOptions().queryKey });
  await waitForArrival();
  for (const cancel of page.getByRole("button", { name: "Cancel", exact: true }).all()) {
    await cancel.click();
  }
  await expect.element(page.getByLabelText("E-mail address", { exact: true })).not.toBeInTheDocument();
  await expect.element(page.getByText("https://ada.example.test/talks", { exact: true })).toBeVisible();
  await expect.element(address).not.toBeInTheDocument();
});

test("says that the change is saved when another read came between the press and the failed read", async () => {
  const { queryClient } = await renderLibrary(mockFilledLibrary);
  const { queryKey } = libraryQueryOptions();
  await press("Edit Profile");
  await page.getByLabelText("Full name", { exact: true }).fill("Ada Lovelace");
  await applyLibraryMock({ calls: { saveProfile: "loading" } });
  await press("Save");
  await expect.poll(() => sentLibraryRequests().length).toBe(1);
  const loadedAt = queryClient.getQueryState(queryKey)?.dataUpdatedAt ?? 0;
  await expect.poll(() => Date.now()).toBeGreaterThan(loadedAt);
  queryClient.setQueryData(queryKey, { ...mockFilledLibrary });
  await applyLibraryMock({ library: "failed" });

  releaseHeldLibraryRequests();

  await expect.element(page.getByRole("alert")).toHaveTextContent(savedText);
});

/**
 * The members of the stored items that hold the first line of an item.
 */
const firstLines = ["fullName", "value", "label", "company", "title", "name", "qualification", "text"];

/**
 * Makes the first line of every item of a library 200 letters long with no blank, so it takes several lines.
 */
const withLongNames = (library: LibraryResponseDto): LibraryResponseDto =>
  JSON.parse(JSON.stringify(library), (key, value: unknown) =>
    firstLines.includes(key) && typeof value === "string" ? value.padEnd(200, "W") : value,
  ) as LibraryResponseDto;

/**
 * Finds the middle of the first line of the first text in a part of the page. It is no number for a part without one.
 */
const middleOfFirstLine = (part: Element | null | undefined): number => {
  const line = document.createRange();
  const first = part == null ? null : document.createTreeWalker(part, NodeFilter.SHOW_TEXT).nextNode();
  if (first !== null) {
    line.selectNodeContents(first);
  }
  const [{ top, bottom } = { top: NaN, bottom: NaN }] = line.getClientRects();
  return (top + bottom) / 2;
};

test.for([
  { names: "one line", library: (stored: LibraryResponseDto) => stored, hasLongNames: false },
  { names: "several lines", library: withLongNames, hasLongNames: true },
])("in a wide window the first line of an item stands on one line with its buttons: $names", async (row) => {
  await resizePage(1200);
  const { headingsNow, screen } = await renderLibrary(row.library({ ...mockFilledLibrary, ...sectionLists }));
  await expect.poll(headingsNow).toEqual(sectionHeadings.en);
  const edits = [...screen.container.querySelectorAll("button")].filter(({ textContent }) => textContent === "Edit");
  const rows = edits.map((edit) => ({ edit, text: edit.parentElement?.previousElementSibling }));
  const heights = rows.map(({ text }) => text?.getBoundingClientRect().height ?? 0);

  expect(rows.length).toBeGreaterThanOrEqual(13);
  expect(heights.every((height) => height > (row.hasLongNames ? 46 : 0))).toBe(true);
  for (const { edit, text } of rows) {
    expect(Math.abs(middleOfFirstLine(text) - middleOfFirstLine(edit)), text?.textContent).toBeLessThan(1.5);
  }
});
