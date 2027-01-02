import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyLibraryMock, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { isInSight } from "./item-form-cases";
import {
  button,
  gapBetween,
  heading,
  languageRows,
  listChangedText,
  phoneWidth,
  renderBullets,
  resizePage,
  rightmostIn,
  showLanguage,
  testBullet,
  withBullets,
} from "./library-test-page";
import { wholeQuestion } from "./section-cases";

const emptyText = "No bullets yet. Say what you did in this role and what came of it.";

const [first, second, third] = [testBullet(1, "Led a team"), testBullet(2, "Cut the cost"), testBullet(3, "Wrote it")];

const role = page.getByRole("group", { name: "Senior engineer", exact: true });

const addButton = button("Add a bullet Senior engineer");

test("shows the empty text and the add button", async () => {
  const { bulletsNow } = await renderBullets();

  await expect.element(addButton).toBeVisible();

  await expect.element(role.getByText(emptyText, { exact: true })).toBeVisible();
  expect(bulletsNow()).toEqual([]);
  expect(gapBetween(role.getByText(emptyText, { exact: true }), addButton)).toBe(16);
});

test("shows bold words bold and a safe link as a link, and a stored wrong scheme as plain text", async () => {
  const runs = [
    { text: "Cut it by ", bold: false },
    { text: "half", bold: true },
    { text: " in ", bold: false },
    { text: "the work", bold: true, link: "https://example.test/work" },
    { text: " and ", bold: false },
    { text: "the trap", bold: false, link: "javascript:alert(1)" },
  ];
  const { bulletsNow, container } = await renderBullets({ ...first, runs });

  await expect.element(role.getByRole("link")).toHaveTextContent("the work");

  const link = role.getByRole("link");
  await expect.element(link).toHaveAttribute("href", "https://example.test/work");
  await expect.element(link).toHaveAttribute("target", "_blank");
  await expect.element(link).toHaveAttribute("rel", "noopener noreferrer");
  expect(bulletsNow()).toEqual(["Cut it by half in the work and the trap"]);
  expect([...container.querySelectorAll("li strong")].map(({ textContent }) => textContent)).toEqual([
    "half",
    "the work",
  ]);
  await expect.element(role.getByText(emptyText, { exact: true })).not.toBeInTheDocument();
});

test.for(languageRows)("shows 2,000 characters whole at 320 pixels: $language", async (row) => {
  await resizePage(phoneWidth);
  const long = "W".repeat(2000);
  const { bulletsNow, container } = await renderBullets(testBullet(1, long), second);
  await showLanguage(row);

  const [item] = container.querySelectorAll("[role='group'] li");

  expect(bulletsNow()).toEqual([long, "Cut the cost"]);
  expect(rightmostIn(item)).toBeLessThanOrEqual(role.element().getBoundingClientRect().right);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
});

test("names the buttons by the number of the bullet, in both languages", async () => {
  await renderBullets(first, second);

  await expect.element(button("Edit Bullet 1")).toBeVisible();
  await expect.element(button("Move up Bullet 2")).toBeVisible();
  await expect.element(button("Delete Bullet 2")).toBeVisible();
  await showLanguage(languageRows[1]);

  await expect.element(button("Editar Viñeta 2")).toBeVisible();
  await expect.element(button("Añadir una viñeta Senior engineer")).toBeVisible();
});

test("the bullets are a list with a disc, 16 pixels apart and 16 pixels in", async () => {
  const { container } = await renderBullets(first, second);
  await expect.element(button("Edit Bullet 1")).toBeVisible();

  const list = role.getByRole("list");
  const items = [...container.querySelectorAll("[role='group'] li")].map((item) => item.getBoundingClientRect());

  expect(getComputedStyle(list.element()).listStyleType).toBe("disc");
  expect(Math.round((items[0]?.left ?? 0) - role.element().getBoundingClientRect().left)).toBe(16);
  expect(Math.round((items[1]?.top ?? 0) - (items[0]?.bottom ?? 0))).toBe(16);
  expect(gapBetween(list, addButton)).toBe(16);
});

test("moves and deletes a bullet", async () => {
  const { bulletsNow, announced } = await renderBullets(first, second, third);
  const roleId = withBullets().jobs[0]?.roles[0]?.id;

  await button("Move up Bullet 3").click();
  await expect.poll(announced).toBe("Bullet: now 2 of 3.");
  await expect.element(button("Move up Bullet 2")).toHaveFocus();
  await button("Move up Bullet 2").click();
  await expect.poll(announced).toBe("Bullet: now 1 of 3.");
  await expect.element(button("Move up Bullet 1")).toHaveFocus();
  expect(bulletsNow()).toEqual(["Wrote it", "Led a team", "Cut the cost"]);
  await button("Delete Bullet 2").click();
  await expect
    .element(page.getByRole("group", { name: wholeQuestion("Delete this bullet? You cannot undo this."), exact: true }))
    .toHaveFocus();
  await button("Delete the bullet").click();

  await expect.element(heading("Senior engineer")).toHaveFocus();
  await expect.poll(announced).toBe("Deleted.");
  expect(bulletsNow()).toEqual(["Wrote it", "Cut the cost"]);
  expect(sentLibraryRequests()).toEqual([
    { operation: "orderBullets", id: roleId, body: { ids: [first.id, third.id, second.id] } },
    { operation: "orderBullets", id: roleId, body: { ids: [third.id, first.id, second.id] } },
    { operation: "deleteBullet", id: first.id, version: 1 },
  ]);
});

test("closes the question of a bullet that another read removed, with focus on the title of the role", async () => {
  const { queryClient, bulletsNow } = await renderBullets(first, second);
  await button("Delete Bullet 1").click();
  await expect.element(page.getByRole("group", { name: /^Delete this bullet/u })).toHaveFocus();
  await applyLibraryMock({ library: withBullets(second) });

  await queryClient.refetchQueries();

  await expect.element(heading("Senior engineer")).toHaveFocus();
  expect(button("Delete the bullet").elements()).toEqual([]);
  expect(bulletsNow()).toEqual(["Cut the cost"]);
});

test("the alert of a moved bullet stands under the title of the role when the bullet is gone", async () => {
  await renderBullets(first, second, third);
  await applyLibraryMock({ calls: { orderBullets: { late: "OrderChanged" } } });
  await button("Move down Bullet 1").click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await applyLibraryMock({ library: withBullets(second, third) });

  releaseHeldLibraryRequests();

  await expect.element(role.getByRole("alert")).toHaveTextContent(listChangedText);
  expect(gapBetween(heading("Senior engineer"), role.getByRole("alert"))).toBe(16);
  await expect.element(heading("Senior engineer")).toHaveFocus();
});

test("the bullets stay under the form of their role", async () => {
  const { bulletsNow } = await renderBullets(first, second);

  await button("Edit Senior engineer").click();

  await expect.element(page.getByLabelText("Role title", { exact: true })).toHaveFocus();
  expect(bulletsNow()).toEqual(["Led a team", "Cut the cost"]);
});

test.for([
  { language: "en", edit: "Edit Senior engineer", field: "Role title", add: "Add a bullet Senior engineer" },
  {
    language: "es",
    edit: "Editar Senior engineer",
    field: "Nombre del puesto",
    add: "Añadir una viñeta Senior engineer",
  },
] as const)("Add a bullet keeps the stored title in its name under the open form: $add", async (row) => {
  await renderBullets(first);
  await setLanguage(row.language);

  await button(row.edit).click();
  await expect.element(button(row.add)).toBeVisible();
  await page.getByLabelText(row.field, { exact: true }).fill("Another title");

  await expect.element(button(row.add)).toBeVisible();
});

test("the disc of a bullet leaves with its text while its form is open, and the list stays a list", async () => {
  const { container } = await renderBullets(first, second);
  const markersNow = () =>
    [...container.querySelectorAll("[role='group'] li")].map((item) => getComputedStyle(item).listStyleType);
  await expect.element(button("Edit Bullet 1")).toBeVisible();
  expect(markersNow()).toEqual(["disc", "disc"]);

  await button("Edit Bullet 1").click();
  await expect.element(page.getByRole("form", { name: "Edit bullet", exact: true })).toBeVisible();

  expect(markersNow()).toEqual(["none", "disc"]);
  expect(container.querySelector("[role='group'] ul")?.getAttribute("role")).toBe("list");

  await button("Cancel").click();
  await expect.element(button("Edit Bullet 1")).toHaveFocus();
  expect(markersNow()).toEqual(["disc", "disc"]);
});

test("the form of a bullet is up to 560 pixels wide", async () => {
  await resizePage(1200);
  await renderBullets(first);

  await button("Edit Bullet 1").click();

  await expect.element(page.getByRole("form")).toBeVisible();
  expect(page.getByRole("form").element().getBoundingClientRect().width).toBe(560);
});

test("shows 200 bullets on the page, in their order and with no paging", async () => {
  const many = Array.from({ length: 200 }, (_, index) => testBullet(index + 1, `Bullet text ${String(index)}`));

  const { bulletsNow } = await renderBullets(...many);

  await expect.poll(bulletsNow).toEqual(many.map(({ runs }) => runs[0]?.text));
  await expect.element(button("Delete Bullet 200")).toBeVisible();
});

test.for(["click", "Enter"] as const)(
  "after the delete of the last of many bullets the title of the role has focus and is in the window: %s",
  async (press) => {
    onTestFinished(() => page.viewport(414, 896));
    await page.viewport(375, 667);
    const text = "Built and tested a list of things with many people. ".repeat(15).trim();
    await renderBullets(...Array.from({ length: 6 }, (_, index) => testBullet(index + 1, `${text} ${String(index)}`)));
    const title = heading("Senior engineer");
    const activate = async (name: string): Promise<void> => {
      if (press === "click") {
        await button(name).click();
      } else {
        (button(name).element() as HTMLElement).focus();
        await userEvent.keyboard("{Enter}");
      }
    };
    await activate("Delete Bullet 6");
    await expect.element(page.getByRole("group", { name: /^Delete this bullet/u })).toHaveFocus();
    expect(isInSight(title)).toBe(false);

    await activate("Delete the bullet");

    await expect.element(title).toHaveFocus();
    await expect.poll(() => isInSight(title)).toBe(true);
    await waitForArrival();
    expect(isInSight(title)).toBe(true);
  },
);
