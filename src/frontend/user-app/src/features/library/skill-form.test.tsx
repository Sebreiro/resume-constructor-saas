import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyLibraryMock, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import type { LibraryMock, LibraryResponseDto, SkillResponseDto } from "@/api";
import { isolatedName } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import {
  tooLongText,
  wrongCharacterText,
  libraryWith,
  testItem,
  testItemId,
  button,
  formField,
  heading,
  renderLibraryScreen,
  kindCases,
} from "./library-test-page";

const skillOf = (number: number, name: string): SkillResponseDto => testItem(number, { name });

const withSkills = (...skills: readonly SkillResponseDto[]): LibraryResponseDto =>
  libraryWith({ skillGroups: [testItem(1, { name: "Programming languages", skills: [...skills] })] });

const [first, second, third] = [skillOf(11, "C#"), skillOf(12, "SQL"), skillOf(13, "<b>Go</b> {{name}}")];

const addSkill = button("Add a skill Programming languages");

const skill = formField("Skill");

const form = page.getByRole("form");

const groupHeading = heading("Programming languages");

const editTyped = page.getByRole("button", { name: /^Edit Typed skil/u });

kindCases({
  edit: {
    name: "an edit of a skill",
    operation: "editSkill",
    library: withSkills(first),
    open: () => button("Edit C#").click(),
    field: skill,
    typed: "Typed skill",
    kept: {
      operation: "editSkill",
      version: 2,
      title: "Edit skill",
      edit: editTyped,
      gone: { library: withSkills(), focus: groupHeading },
    },
    changed: {
      library: withSkills({ ...first, version: 3, name: "Other skill" }),
      savedText: "Other skill",
      version: 3,
      edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) skill$/u }),
    },
    gone: { what: "item", library: withSkills(), focus: groupHeading },
  },
  add: {
    name: "a new skill",
    operation: "addSkill",
    library: withSkills(first),
    open: () => addSkill.click(),
    field: skill,
    typed: "Typed skill",
    kept: {
      operation: "editSkill",
      version: 1,
      title: "Edit skill",
      edit: editTyped,
      gone: { library: withSkills(first), focus: groupHeading },
    },
    gone: { what: "parent", library: libraryWith({}), focus: heading("Skills") },
  },
  list: {
    name: "the skills",
    items: [
      { item: first, name: "C#" },
      { item: second, name: "SQL" },
      { item: third, name: "<b>Go</b> {{name}}" },
    ],
    libraryWith: (items) => withSkills(...items),
    order: "orderSkills",
    remove: "deleteSkill",
    ownerId: testItemId(1),
    addName: "Add a skill Programming languages",
    movedText: (position, total) => `${isolatedName("C#")}: now ${String(position)} of ${String(total)}.`,
    questionOf: (name) => `Delete “${isolatedName(name)}”? You cannot undo this.`,
    confirmText: "Delete the skill",
    heading: groupHeading,
  },
});

/**
 * Renders a page with one group and puts focus on its "Add a skill", so the keyboard alone goes on from there.
 *
 * @returns The readers of the skills and of the announcement region.
 */
const renderAtAddSkill = async (mock: LibraryMock = {}) => {
  const { textsIn, announced } = await renderLibraryScreen({ library: withSkills(), ...mock });
  const element = addSkill.element();
  if (element instanceof HTMLElement) {
    element.focus();
  }
  await expect.element(addSkill).toHaveFocus();
  return { announced, skillsNow: () => textsIn("skills", "li p") };
};

const bodiesNow = () => sentLibraryRequests().map(({ body }) => body);

test("one skill after another is added with Enter, the word and Enter", async () => {
  const { announced, skillsNow } = await renderAtAddSkill();

  for (const name of ["C#", "SQL", "Go"]) {
    await userEvent.keyboard("{Enter}");
    await expect.element(page.getByRole("form", { name: "New skill", exact: true })).toBeVisible();
    await expect.element(skill).toHaveFocus();
    await expect.poll(announced).toBe("");
    await userEvent.keyboard(`${name}{Enter}`);
    await expect.element(addSkill).toHaveFocus();
    await expect.poll(announced).toBe("Added.");
    await expect.element(form).not.toBeInTheDocument();
  }

  expect(skillsNow()).toEqual(["C#", "SQL", "Go"]);
  expect(sentLibraryRequests()).toEqual(
    ["C#", "SQL", "Go"].map((name) => ({ operation: "addSkill", id: testItemId(1), body: { name } })),
  );
});

test("a second Enter while the save runs sends nothing", async () => {
  const { skillsNow } = await renderAtAddSkill({ calls: { addSkill: "loading" } });
  await userEvent.keyboard("{Enter}");
  await expect.element(skill).toHaveFocus();
  await userEvent.keyboard("SQL{Enter}");
  await expect.poll(sentLibraryRequests).toHaveLength(1);

  await userEvent.keyboard("{Enter}");
  await waitForArrival();
  releaseHeldLibraryRequests();

  await expect.element(addSkill).toHaveFocus();
  expect(bodiesNow()).toEqual([{ name: "SQL" }]);
  expect(skillsNow()).toEqual(["SQL"]);
});

test("a save that fails keeps the word, and Save sends it again", async () => {
  const { skillsNow } = await renderAtAddSkill({ calls: { addSkill: "failed" } });
  await userEvent.keyboard("{Enter}");
  await expect.element(skill).toHaveFocus();
  await userEvent.keyboard("SQL{Enter}");
  await expect.element(form.getByRole("alert")).toHaveTextContent("The server failed to answer. Try again.");
  await expect.element(skill).toHaveValue("SQL");
  await applyLibraryMock({ calls: { addSkill: "ok" } });

  await button("Save").click();

  await expect.element(addSkill).toHaveFocus();
  expect(bodiesNow()).toEqual([{ name: "SQL" }, { name: "SQL" }]);
  expect(skillsNow()).toEqual(["SQL"]);
});

test("a comma splits nothing, and the same skill twice is two skills", async () => {
  const { skillsNow } = await renderAtAddSkill();

  for (const name of ["C#, SQL", "C#, SQL"]) {
    await userEvent.keyboard("{Enter}");
    await expect.element(skill).toHaveFocus();
    await userEvent.keyboard(`${name}{Enter}`);
    await expect.element(addSkill).toHaveFocus();
  }

  expect(skillsNow()).toEqual(["C#, SQL", "C#, SQL"]);
  expect(bodiesNow()).toEqual([{ name: "C#, SQL" }, { name: "C#, SQL" }]);
});

test("says what is wrong with a skill, and takes the line away with the next key", async () => {
  await renderAtAddSkill({ calls: { addSkill: [{ field: "name", code: "Invalid" }] } });
  await addSkill.click();
  await expect.element(skill).toBeRequired();
  await expect.element(skill).toHaveAttribute("autocomplete", "off");

  for (const [name, text] of [
    ["  ", "Enter the skill."],
    ["W".repeat(201), tooLongText],
    ["SQL", wrongCharacterText],
  ] as const) {
    await skill.fill(name);
    await button("Save").click();
    await expect.element(skill).toHaveAccessibleDescription(text);
    await expect.element(skill).toHaveFocus();
  }
  expect(bodiesNow()).toEqual([{ name: "SQL" }]);
  await skill.fill("Go");

  await expect.element(skill).not.toHaveAttribute("aria-invalid", "true");
});
