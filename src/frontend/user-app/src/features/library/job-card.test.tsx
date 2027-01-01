import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import { sentLibraryRequests } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { button, heading, renderLibraryScreen, testBullet, testJob, testRole, withJobs } from "./library-test-page";

const [firstBullet, secondBullet] = [testBullet(1, "Led a team"), testBullet(2, "Cut the cost")];

const senior = testRole(1, "Senior engineer", { bullets: [firstBullet] });

const junior = testRole(2, "Engineer", { start: "2019", end: "2021-02" });

const works = { ...testJob(1, "Example Works", senior, junior), description: "A maker of everything" };

const card = page.getByRole("group", { name: "Example Works", exact: true });

const form = page.getByRole("form");

const field = (label: string) => form.getByLabelText(label, { exact: true });

test("is a group named by the company with the headings of level 3 and 4", async () => {
  await renderLibraryScreen({ library: withJobs(works) });

  await expect.element(card.getByRole("heading", { level: 3, name: "Example Works", exact: true })).toBeVisible();
  await expect.element(card.getByText("A maker of everything", { exact: true })).toBeVisible();
  const role = card.getByRole("group", { name: "Senior engineer", exact: true });
  await expect.element(role.getByRole("heading", { level: 4, name: "Senior engineer", exact: true })).toBeVisible();
  await expect.element(role.getByText("March 2021 – present", { exact: true })).toBeVisible();
  const names = card
    .getByRole("button")
    .elements()
    .map((element) => element.textContent);
  expect(names.slice(0, 2)).toEqual(["Edit", "Delete"]);
});

test("leaves out a description that is not entered", async () => {
  await renderLibraryScreen({ library: withJobs({ ...works, description: null }) });

  await expect.element(heading("Example Works")).toBeVisible();

  const text = heading("Example Works").element().parentElement;
  expect(text?.textContent).toBe("Example Works");
});

test("edits the company in place while the roles stay, and sends every value", async () => {
  const { jobsNow, rolesNow, announced } = await renderLibraryScreen({ library: withJobs(works) });

  await button("Edit Example Works").click();

  await expect.element(page.getByRole("form", { name: "Edit job", exact: true })).toBeVisible();
  await expect.element(field("Company")).toHaveFocus();
  await expect.element(field("Role title")).not.toBeInTheDocument();
  expect(rolesNow()).toEqual(["Senior engineer", "Engineer"]);
  await expect.element(card).toBeVisible();
  await field("Company").fill("Sample Labs");
  await field("One-line description (optional)").fill("");
  await button("Save").click();

  await expect.element(button("Edit Sample Labs")).toHaveFocus();
  expect(announced()).toBe("Saved.");
  expect(jobsNow()).toEqual(["Sample Labs"]);
  expect(rolesNow()).toEqual(["Senior engineer", "Engineer"]);
  expect(sentLibraryRequests()).toEqual([
    { operation: "editJob", id: works.id, body: { version: 1, company: "Sample Labs" } },
  ]);
});

test("closes the unchanged form of a job without a request", async () => {
  await renderLibraryScreen({ library: withJobs(works) });
  await button("Edit Example Works").click();

  await button("Save").click();

  await expect.element(button("Edit Example Works")).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

const withCounts = (roles: number, bullets: number) =>
  withJobs(
    testJob(
      1,
      "Example Works",
      ...Array.from({ length: roles }, (_, index) =>
        testRole(index + 1, `Role ${String(index)}`, {
          bullets: index > 0 ? [] : [firstBullet, secondBullet].slice(0, bullets),
        }),
      ),
    ),
  );

test.for([
  { language: "en", roles: 1, bullets: 0, text: "Delete “Example Works” with 1 role? You cannot undo this." },
  { language: "en", roles: 2, bullets: 0, text: "Delete “Example Works” with 2 roles? You cannot undo this." },
  {
    language: "en",
    roles: 1,
    bullets: 1,
    text: "Delete “Example Works” with 1 role and 1 bullet? You cannot undo this.",
  },
  {
    language: "en",
    roles: 2,
    bullets: 2,
    text: "Delete “Example Works” with 2 roles and 2 bullets? You cannot undo this.",
  },
  { language: "es", roles: 1, bullets: 0, text: "¿Eliminar «Example Works» con 1 puesto? No podrás deshacerlo." },
  { language: "es", roles: 2, bullets: 0, text: "¿Eliminar «Example Works» con 2 puestos? No podrás deshacerlo." },
  {
    language: "es",
    roles: 1,
    bullets: 1,
    text: "¿Eliminar «Example Works» con 1 puesto y 1 viñeta? No podrás deshacerlo.",
  },
  {
    language: "es",
    roles: 2,
    bullets: 2,
    text: "¿Eliminar «Example Works» con 2 puestos y 2 viñetas? No podrás deshacerlo.",
  },
] as const)("says how many roles and bullets go with it: $language, $roles and $bullets", async (row) => {
  const { container } = await renderLibraryScreen({ library: withCounts(row.roles, row.bullets) });
  await expect.element(heading("Example Works")).toBeVisible();
  await setLanguage(row.language);

  await button(row.language === "en" ? "Delete Example Works" : "Eliminar Example Works").click();

  await expect.element(page.getByRole("group", { name: row.text, exact: true })).toHaveFocus();
  expect(container.textContent).not.toContain("{{");
});

test.for(["<b>Ada</b>", "{{roles}} {{name}}", "$t(page.title)", "&amp; “quoted”"])(
  "shows a company and a role named %s as they were typed",
  async (name) => {
    const { jobsNow, rolesNow, container } = await renderLibraryScreen({
      library: withJobs(testJob(1, name, testRole(1, name))),
    });
    await expect.poll(jobsNow).toEqual([name]);

    await button(`Delete ${name}`).click();

    await expect
      .element(page.getByRole("group", { name: `Delete “${name}” with 1 role? You cannot undo this.`, exact: true }))
      .toBeVisible();
    expect(rolesNow()).toEqual([name]);
    expect(container.querySelector("b")).toBeNull();
  },
);

test.for([
  { language: "en", edit: "Edit" },
  { language: "es", edit: "Editar" },
] as const)("a company of 200 characters with no space wraps in the card at 320 pixels: $language", async (row) => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(320, 800);
  const long = "W".repeat(200);
  const job = { ...testJob(1, long, testRole(1, long, { location: long })), description: "D".repeat(300) };
  await renderLibraryScreen({ library: withJobs(job) });
  await setLanguage(row.language);
  await expect.element(page.getByText(row.edit, { exact: true }).first()).toBeVisible();

  const box = page.getByRole("group", { name: long, exact: true }).first().element();
  const right = Math.max(...[...box.querySelectorAll("*")].map((part) => part.getBoundingClientRect().right));

  expect(right).toBeLessThanOrEqual(box.getBoundingClientRect().right - 16);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});
