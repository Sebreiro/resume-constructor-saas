import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { applyLibraryMock, sentLibraryRequests } from "@/api";
import type { RoleResponseDto } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { button, heading, renderLibraryScreen, testBullet, testJob, testRole, withJobs } from "./library-test-page";

const senior = testRole(1, "Senior engineer", { location: "Lisbon" });

const junior = testRole(2, "Engineer", { start: "2019", end: "2021-02", bullets: [testBullet(1, "Led a team")] });

const withRoles = (...roles: readonly RoleResponseDto[]) => withJobs(testJob(1, "Example Works", ...roles));

const roleOf = (title: string) => page.getByRole("group", { name: title, exact: true });

const buttonsOf = (title: string): (string | null)[] => {
  const nameId = heading(title).element().id;
  return page
    .getByRole("button")
    .elements()
    .filter((element) => element.getAttribute("aria-labelledby")?.split(" ").at(-1) === nameId)
    .map(({ textContent }) => textContent)
    .filter((text) => text !== "Add a bullet");
};

const confirm = button("Delete the role");

test.for([
  { language: "en", start: "2021-03", end: null, text: "March 2021 – present" },
  { language: "en", start: "2019", end: "2021-02", text: "2019 – February 2021" },
  { language: "en", start: "2018", end: "2019", text: "2018 – 2019" },
  { language: "en", start: "2018-01", end: "2018-01", text: "January 2018 – January 2018" },
  { language: "es", start: "2021-03", end: null, text: "marzo de 2021 – actualidad" },
  { language: "es", start: "2019", end: "2021-02", text: "2019 – febrero de 2021" },
  { language: "es", start: "2018", end: "2019", text: "2018 – 2019" },
  { language: "es", start: "2018-01", end: "2018-01", text: "enero de 2018 – enero de 2018" },
] as const)("shows each form of the dates: $language, $text", async ({ language, start, end, text }) => {
  await renderLibraryScreen({ library: withRoles({ ...senior, start, end }) });
  await setLanguage(language);

  await expect.element(roleOf("Senior engineer").getByText(text, { exact: true })).toBeVisible();

  await expect.element(roleOf("Senior engineer").getByText("Lisbon", { exact: true })).toBeVisible();
});

test("has no Delete and no move buttons while it is the only one", async () => {
  await renderLibraryScreen({ library: withRoles(senior) });

  await expect.element(heading("Senior engineer")).toBeVisible();

  expect(buttonsOf("Senior engineer")).toEqual(["Edit"]);
});

test("shows both with a second role", async () => {
  await renderLibraryScreen({ library: withRoles(senior, junior) });

  await expect.element(heading("Engineer")).toBeVisible();

  const all = ["Edit", "Move up", "Move down", "Delete"];
  expect([buttonsOf("Senior engineer"), buttonsOf("Engineer")]).toEqual([all, all]);
});

test.for([
  { title: "Senior engineer", text: "Delete “Senior engineer”? You cannot undo this.", language: "en" },
  { title: "Engineer", text: "Delete “Engineer” with 1 bullet? You cannot undo this.", language: "en" },
  { title: "Engineer", text: "¿Eliminar «Engineer» con 1 viñeta? No podrás deshacerlo.", language: "es" },
] as const)("deletes one of two roles, and the question says what goes: $text", async ({ title, text, language }) => {
  const { rolesNow, announced } = await renderLibraryScreen({ library: withRoles(senior, junior) });
  await setLanguage(language);
  const isEnglish = language === "en";

  await button(`${isEnglish ? "Delete" : "Eliminar"} ${title}`).click();
  await expect.element(page.getByRole("group", { name: text, exact: true })).toHaveFocus();
  await button(isEnglish ? "Delete the role" : "Eliminar el puesto").click();

  await expect.element(heading("Example Works")).toHaveFocus();
  await expect.poll(announced).toBe(isEnglish ? "Deleted." : "Eliminado.");
  const left = title === "Engineer" ? senior : junior;
  expect(rolesNow()).toEqual([left.title]);
  const deleted = title === "Engineer" ? junior : senior;
  expect(sentLibraryRequests()).toEqual([{ operation: "deleteRole", id: deleted.id, version: 1 }]);
});

test("closes the question of a role that another read removed, and gives focus to the company", async () => {
  const { queryClient, rolesNow } = await renderLibraryScreen({ library: withRoles(senior, junior) });
  await button("Delete Senior engineer").click();
  await expect.element(page.getByRole("group", { name: /^Delete “Senior engineer”/u })).toHaveFocus();
  await applyLibraryMock({ library: withRoles(junior) });

  await queryClient.refetchQueries();

  await expect.element(heading("Example Works")).toHaveFocus();
  expect(confirm.elements()).toEqual([]);
  expect(rolesNow()).toEqual(["Engineer"]);
});

test("shows that the role is the only one when another tab deleted the others, and the red button waits", async () => {
  await renderLibraryScreen({ library: withRoles(senior, junior) });
  await button("Delete Senior engineer").click();
  const question = page.getByRole("group", { name: /^Delete “Senior engineer”/u });
  await applyLibraryMock({ library: withRoles(senior), calls: { deleteRole: "LastRole" } });

  await confirm.click();

  await expect
    .element(question.getByRole("alert"))
    .toHaveTextContent(
      "This is the only role of the job, so it cannot be deleted. Delete the whole job, or add another role first.",
    );
  await expect.element(confirm).toHaveAttribute("aria-disabled", "true");
  await expect.element(confirm).toHaveFocus();
  expect(buttonsOf("Senior engineer")).toEqual(["Edit"]);
  await confirm.click({ force: true });
  await button("Keep it").click();
  await expect.element(button("Edit Senior engineer")).toHaveFocus();
  expect(sentLibraryRequests()).toHaveLength(1);
});
