import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import { applyLibraryMock, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import type { BulletResponseDto } from "@/api";
import { setLanguage } from "@/shared/i18n";
import {
  button,
  gapBetween,
  heading,
  languageRows,
  listChangedText,
  renderLibraryScreen,
  testBullet,
  testJob,
  testRole,
  withJobs,
} from "./library-test-page";

const emptyText = "No bullets yet. Say what you did in this role and what came of it.";

const [first, second, third] = [testBullet(1, "Led a team"), testBullet(2, "Cut the cost"), testBullet(3, "Wrote it")];

const role = page.getByRole("group", { name: "Senior engineer", exact: true });

const addButton = button("Add a bullet Senior engineer");

const withBullets = (...bullets: readonly BulletResponseDto[]) =>
  withJobs(testJob(1, "Example Works", testRole(1, "Senior engineer", { bullets: [...bullets] })));

const renderBullets = async (...bullets: readonly BulletResponseDto[]) => {
  const rendered = await renderLibraryScreen({ library: withBullets(...bullets) });
  return { ...rendered, bulletsNow: () => rendered.textsOf("[role='group'] li p[dir]") };
};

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

test.for(languageRows)("shows 2,000 characters whole at 320 pixels: $language", async ({ language, edit }) => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(320, 800);
  const long = "W".repeat(2000);
  const { bulletsNow, container } = await renderBullets(testBullet(1, long), second);
  await setLanguage(language);
  await expect.element(page.getByText(edit, { exact: true }).first()).toBeVisible();

  const [item] = container.querySelectorAll("[role='group'] li");
  const right = Math.max(...[...(item?.querySelectorAll("*") ?? [])].map((part) => part.getBoundingClientRect().right));

  expect(bulletsNow()).toEqual([long, "Cut the cost"]);
  expect(right).toBeLessThanOrEqual(role.element().getBoundingClientRect().right);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});

test("names the buttons by the number of the bullet, in both languages", async () => {
  await renderBullets(first, second);

  await expect.element(button("Edit Bullet 1")).toBeVisible();
  await expect.element(button("Move up Bullet 2")).toBeVisible();
  await expect.element(button("Delete Bullet 2")).toBeVisible();
  await setLanguage("es");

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
    .element(page.getByRole("group", { name: "Delete this bullet? You cannot undo this.", exact: true }))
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
