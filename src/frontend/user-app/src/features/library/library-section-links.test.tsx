import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import {
  applyLibraryMock,
  mockEmptyLibrary,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentLibraryRequests,
} from "@/api";
import type { LibraryCallAnswer, LibraryOperationName } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { makeTallPage } from "./item-form-cases";
import { LibraryScreen } from "./library-screen";
import {
  button,
  heading,
  headingsIn,
  renderLibraryScreen,
  renderWithLibrary,
  resizePage,
  sectionHeadings,
  sectionLists,
  testEmail,
  testPhone,
} from "./library-test-page";

const links = page.getByRole("navigation", { name: "Sections of your library", exact: true });

const linkTo = (name: string) => links.getByRole("link", { name, exact: true });

const addresses = [
  ["Profile", "/library#profile"],
  ["Summaries", "/library#summaries"],
  ["Work experience", "/library#experience"],
  ["Education", "/library#education"],
  ["Skills", "/library#skills"],
  ["Languages", "/library#languages"],
  ["Projects", "/library#projects"],
  ["Certifications", "/library#certifications"],
  ["Your own sections", "/library#own-sections"],
] as const;

const topOf = (name: string): number => Math.round(heading(name).element().getBoundingClientRect().top);

/**
 * Reads what each link says, where it leads, and whether it is marked as the page that is open.
 */
const linksNow = () =>
  links
    .getByRole("listitem")
    .getByRole("link")
    .elements()
    .map((link) => [link.textContent, link.getAttribute("href"), link.getAttribute("aria-current")]);

test("is a named navigation with a list of one link for each section", async () => {
  await renderLibraryScreen({});

  await expect.element(links.getByRole("list")).toHaveAttribute("role", "list");
  expect(linksNow()).toEqual(addresses.map(([name, address]) => [name, address, null]));
});

test.for([
  { language: "en", what: "an empty library", library: mockEmptyLibrary },
  { language: "en", what: "a filled library", library: { ...mockFilledLibrary, ...sectionLists } },
  { language: "es", what: "an empty library", library: mockEmptyLibrary },
  { language: "es", what: "a filled library", library: { ...mockFilledLibrary, ...sectionLists } },
] as const)(
  "the headings stand in their fixed order, and each link has the text of its heading: $what, $language",
  async ({ language, library }) => {
    const { container } = await renderLibraryScreen({ library });

    await setLanguage(language);

    await expect.poll(() => headingsIn(container)).toEqual(sectionHeadings[language]);
    const shown = page.getByRole("navigation").getByRole("link").elements();
    expect(shown.map(({ textContent }) => ["H2", textContent])).toEqual(
      sectionHeadings[language].filter(([level]) => level === "H2"),
    );
  },
);

test("is not on the page while the library loads and after a failed load", async () => {
  const { queryClient } = await renderWithLibrary(<LibraryScreen />, { library: "loading" });
  await expect.element(page.getByText("Loading your library…", { exact: true })).toBeVisible();
  expect(page.getByRole("navigation").elements()).toEqual([]);

  await applyLibraryMock({ library: "failed" });
  await queryClient.refetchQueries();

  await expect.element(page.getByRole("alert")).toBeVisible();
  expect(page.getByRole("navigation").elements()).toEqual([]);
});

test.for(addresses)("a press on '%s' brings its heading up with 16 px above and focus on it, twice", async ([name]) => {
  await makeTallPage(300);
  await renderLibraryScreen({ library: mockFilledLibrary });

  for (const press of ["first", "second"]) {
    await linkTo(name).click();

    await expect.element(heading(name), { message: `the ${press} press` }).toHaveFocus();
    await expect.poll(() => topOf(name)).toBe(16);
    window.scrollTo({ top: 0, behavior: "instant" });
  }
});

test("with the keyboard Tab goes on with the first control of the section", async () => {
  await renderLibraryScreen({});
  linkTo("Work experience").element().focus();

  await userEvent.keyboard("{Enter}");
  await expect.element(heading("Work experience")).toHaveFocus();
  await userEvent.tab();

  await expect.element(button("Add a job")).toHaveFocus();
});

test("a press leaves a changed form as it is, and asks nothing", async () => {
  const { announced } = await renderLibraryScreen({ library: mockFilledLibrary });
  await button("Edit E-mail ada@example.test").click();
  const field = page.getByLabelText("E-mail address", { exact: true });
  await field.fill("grace@example.test");
  const typed = field.element();

  await linkTo("Work experience").click();

  await expect.element(heading("Work experience")).toHaveFocus();
  await waitForArrival();
  expect(field.element()).toBe(typed);
  await expect.element(field).toHaveValue("grace@example.test");
  await expect.element(page.getByRole("alert")).not.toBeInTheDocument();
  await expect.element(heading("Work experience")).toHaveFocus();
  expect(announced()).toBe("");
});

test.for([
  { what: "an unchanged form", open: "Edit E-mail ada@example.test", part: page.getByRole("form") },
  {
    what: "a question",
    open: "Delete E-mail ada@example.test",
    part: page.getByRole("group", { name: /^Delete this contact\?/u }),
  },
])("a press leaves $what open", async ({ open, part }) => {
  await renderLibraryScreen({ library: mockFilledLibrary });
  await button(open).click();
  await expect.element(part).toBeVisible();

  await linkTo("Profile").click();

  await expect.element(heading("Profile")).toHaveFocus();
  await expect.element(part).toBeVisible();
});

test("a press with a key for another tab moves nothing here", async () => {
  await renderLibraryScreen({});
  const link = linkTo("Work experience").element();
  link.focus();
  const stayHere = (event: Event): void => {
    event.preventDefault();
  };
  window.addEventListener("click", stayHere, { once: true });

  link.dispatchEvent(new MouseEvent("click", { bubbles: true, cancelable: true, ctrlKey: true }));
  await waitForArrival();

  await expect.element(linkTo("Work experience")).toHaveFocus();
});

test.for([
  { language: "en", label: "Sections of your library" },
  { language: "es", label: "Secciones de tu biblioteca" },
] as const)("the links wrap between two links on a narrow page: $language", async ({ language, label }) => {
  await resizePage(320);
  await renderLibraryScreen({});
  await setLanguage(language);
  const nav = page.getByRole("navigation", { name: label, exact: true });
  await expect.element(nav).toBeVisible();
  const boxes = () =>
    nav
      .getByRole("link")
      .elements()
      .map((link) => link.getBoundingClientRect());

  const [first, second] = boxes();
  expect((second?.left ?? 0) - (first?.right ?? 0)).toBeCloseTo(16, 0);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
  nav.element().setAttribute("style", "width: 110px");

  const [upper, lower] = boxes();
  expect(lower?.top).toBe(upper?.bottom);
  expect(lower?.left).toBe(upper?.left);
  expect([upper, lower].map((box) => Math.round(box?.height ?? 0))).toEqual([31, 31]);
});

/**
 * A change of the contact of the filled library, by what a user presses and what the page shows of its end.
 */
interface RunningChange {
  readonly name: string;

  readonly operation: LibraryOperationName;

  /** Starts the change, and sees that it runs. */
  readonly start: () => Promise<void>;

  /** What the page announces after a good end, whole. */
  readonly done: RegExp;

  /** Sees what the page shows after a failure. */
  readonly expectKept: () => Promise<void>;
}

const email = page.getByLabelText("E-mail address", { exact: true });

const question = page.getByRole("group", { name: /^Delete this contact\?/u });

const runningChanges: readonly [RunningChange, ...RunningChange[]] = [
  {
    name: "a save",
    operation: "editContact",
    start: async () => {
      await button("Edit E-mail ada@example.test").click();
      await email.fill("grace@example.test");
      await userEvent.keyboard("{Enter}");
      await expect.element(page.getByRole("form")).toHaveAttribute("aria-busy", "true");
    },
    done: /^Saved\.$/u,
    expectKept: async () => {
      await expect.element(email).toHaveValue("grace@example.test");
      await expect.element(page.getByRole("form").getByRole("alert")).toBeInTheDocument();
    },
  },
  {
    name: "a delete",
    operation: "deleteContact",
    start: async () => {
      await button("Delete E-mail ada@example.test").click();
      await button("Delete the contact").click();
      await expect.element(question).toHaveAttribute("aria-busy", "true");
    },
    done: /^Deleted\.$/u,
    expectKept: () => expect.element(question.getByRole("alert")).toBeInTheDocument(),
  },
  {
    name: "a move",
    operation: "orderContacts",
    start: async () => {
      await button("Move down E-mail ada@example.test").click();
      await expect.element(button("Move down E-mail ada@example.test")).toHaveAttribute("aria-disabled", "true");
    },
    done: /^(?:E-mail|\u2068E-mail\u2069): now 2 of 2\.$/u,
    expectKept: () =>
      expect.element(page.getByRole("region", { name: "Contacts" }).getByRole("alert")).toBeInTheDocument(),
  },
];

/**
 * Starts a change whose answer is held, and waits until the server has it, so its answer can be let go from then on.
 *
 * @param change - The change.
 */
const startHeld = async ({ start }: RunningChange): Promise<void> => {
  await start();
  await expect.poll(() => sentLibraryRequests()).toHaveLength(1);
};

/**
 * Starts a change whose answer is held, and goes to the work experience meanwhile.
 *
 * @param change - The change.
 * @param answer - The answer of the server.
 * @returns The reader of the announcement region, and the check that focus and the view stayed at that section.
 */
const goOnDuring = async (change: RunningChange, answer: LibraryCallAnswer) => {
  await makeTallPage(300);
  const { announced } = await renderLibraryScreen({
    library: { ...mockFilledLibrary, contacts: [testEmail, testPhone] },
    calls: { [change.operation]: answer },
  });
  await startHeld(change);
  await linkTo("Work experience").click();
  await expect.element(heading("Work experience")).toHaveFocus();
  await expect.poll(() => topOf("Work experience")).toBe(16);

  return {
    announced,
    expectStayed: async (): Promise<void> => {
      await waitForArrival();
      await expect.element(heading("Work experience")).toHaveFocus();
      expect(Math.abs(topOf("Work experience") - 16)).toBeLessThanOrEqual(1);
    },
  };
};

test.for(runningChanges)("$name that ends well leaves the user at the section of the link", async (change) => {
  const { announced, expectStayed } = await goOnDuring(change, "loading");

  releaseHeldLibraryRequests();

  await expect.poll(announced).toMatch(change.done);
  await expect.element(page.getByRole("form")).not.toBeInTheDocument();
  await expect.element(question).not.toBeInTheDocument();
  await expectStayed();
});

test.for(runningChanges)(
  "$name that fails leaves the user at the section, and says so in its place",
  async (change) => {
    const { expectStayed } = await goOnDuring(change, { late: "failed" });

    releaseHeldLibraryRequests();

    await change.expectKept();
    await expectStayed();
  },
);

test("a save that ends well leaves the user in the header", async () => {
  await renderWithLibrary(
    <>
      <button type="button">Elsewhere</button>
      <LibraryScreen />
    </>,
    { library: mockFilledLibrary, calls: { editContact: "loading" } },
  );
  await expect.element(heading("Contacts")).toBeVisible();
  await startHeld(runningChanges[0]);
  button("Elsewhere").element().focus();

  releaseHeldLibraryRequests();

  await expect.element(page.getByText("Saved.", { exact: true })).toBeInTheDocument();
  await waitForArrival();
  await expect.element(button("Elsewhere")).toHaveFocus();
});
