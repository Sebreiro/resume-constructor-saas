import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { mockFilledLibrary } from "@/api";
import { libraryKinds } from "./library-kinds";
import type { ListedKind } from "./library-kinds";
import {
  button,
  libraryWith,
  renderLibraryScreen,
  sectionLists,
  testBullet,
  testEmail,
  testJob,
  testRole,
} from "./library-test-page";

/**
 * A library with one item of each kind.
 */
const library = libraryWith({
  ...sectionLists,
  profile: mockFilledLibrary.profile,
  contacts: [testEmail],
  jobs: [testJob(1, "Example Works", testRole(1, "Engineer", { bullets: [testBullet(1, "Led a team")] }))],
});

/**
 * How the page opens the two forms of each kind: the button and the title of the form of a new item, and the same of
 * the one of a stored item. A kind that is not in this table does not compile.
 */
const openings: Readonly<
  Record<ListedKind, Readonly<Record<"add" | "edit", readonly [button: string, title: string]>>>
> = {
  contact: { add: ["Add a contact", "New contact"], edit: ["Edit E-mail ada@example.test", "Edit contact"] },
  job: { add: ["Add a job", "New job"], edit: ["Edit Example Works", "Edit job"] },
  role: { add: ["Add a role Example Works", "New role"], edit: ["Edit Engineer", "Edit role"] },
  bullet: { add: ["Add a bullet Engineer", "New bullet"], edit: ["Edit Bullet 1", "Edit bullet"] },
  summary: { add: ["Add a summary", "New summary"], edit: ["Edit Backend roles", "Edit summary"] },
  education: {
    add: ["Add an education entry", "New education entry"],
    edit: ["Edit Diploma in Testing", "Edit education entry"],
  },
  skillGroup: { add: ["Add a skill group", "New skill group"], edit: ["Edit Example tools", "Edit skill group"] },
  skill: { add: ["Add a skill Example tools", "New skill"], edit: ["Edit Sample editor", "Edit skill"] },
  language: { add: ["Add a language", "New language"], edit: ["Edit Esperanto", "Edit language"] },
  project: { add: ["Add a project", "New project"], edit: ["Edit Example planner", "Edit project"] },
  certification: {
    add: ["Add a certification", "New certification"],
    edit: ["Edit Example certificate", "Edit certification"],
  },
  ownSection: { add: ["Add a section", "New section"], edit: ["Edit Volunteering", "Edit section"] },
  ownItem: { add: ["Add an item Volunteering", "New item"], edit: ["Edit Example festival", "Edit item"] },
};

const openingsOf = new Map(Object.entries(openings));

test.for(Object.keys(libraryKinds))(
  "both forms of a kind show their title, and a field that has focus: %s",
  async (kind) => {
    const forms = Object.values(openingsOf.get(kind) ?? {});
    expect(forms).toHaveLength(2);
    await renderLibraryScreen({ library });

    for (const [name, title] of forms) {
      await button(name).click();

      const form = page.getByRole("form", { name: title, exact: true });
      await expect.element(form.getByText(title, { exact: true })).toBeVisible();
      await expect.element(form.getByRole("textbox").first()).toBeVisible();
      await expect.poll(() => form.element().contains(document.activeElement)).toBe(true);
      await button("Cancel").click();
      await expect.element(button(name)).toHaveFocus();
    }
  },
);

test("the page has an add button for each kind that has a form, and no other one", async () => {
  const { container } = await renderLibraryScreen({ library });
  const names = [...container.querySelectorAll("button")].map(
    (element) => element.getAttribute("aria-label") ?? element.textContent,
  );

  expect(names.filter((name) => name.startsWith("Add ")).toSorted()).toEqual(
    Object.values(openings)
      .map(({ add: [name] }) => name)
      .toSorted(),
  );
});
