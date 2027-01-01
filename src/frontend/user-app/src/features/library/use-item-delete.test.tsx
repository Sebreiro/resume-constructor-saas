import { useQuery } from "@tanstack/react-query";
import { expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import { ApiHttpError, applyAccountMock, applyLibraryMock, libraryQueryOptions, mockFilledLibrary } from "@/api";
import type { LibraryChange, LibraryResponseDto, ProblemCode } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { renderScreen } from "@/shared/testing";
import { useAnnouncement } from "./announcement-region";
import { DeleteQuestion } from "./delete-question";
import { ItemActions } from "./item-actions";
import { useLibraryPage } from "./use-library-page";

type Role = LibraryResponseDto["jobs"][number]["roles"][number];

const role: Role = {
  id: "01980000-0000-7000-8000-000000000031",
  version: 1,
  title: "Senior engineer",
  start: "2021-03",
  bullets: [],
};

const secondRole: Role = { ...role, id: "01980000-0000-7000-8000-000000000032", title: "Engineer" };

/**
 * The filled library with these roles in its one job.
 */
const withRoles = (...roles: readonly Role[]): LibraryResponseDto => ({
  ...mockFilledLibrary,
  jobs: mockFilledLibrary.jobs.map((job) => ({ ...job, roles: [...roles] })),
});

/**
 * Deletes a role of the test page. It stands for the call of a role.
 */
const remove = vi.fn<(id: string, version: number) => Promise<LibraryChange>>();

/**
 * A page with the roles of one job, each with its question. The only role of the job has no "Delete".
 */
const TestRoles = ({ library }: { readonly library: LibraryResponseDto }) => {
  const { t } = useTranslation("library");
  const { text, announce } = useAnnouncement();
  const libraryPage = useLibraryPage(library, { announce, onSavedNotRead: vi.fn() });
  const { focus, openPart, library: shown } = libraryPage;

  return shown.jobs.map(({ id: jobId, company, roles }) => (
    <section key={jobId}>
      <p role="status">{text}</p>
      <h3 id={focus.idOf({ spot: "heading", kind: "job", id: jobId })} tabIndex={-1}>
        {company}
      </h3>
      {roles.map(({ id, title, version }) => (
        <div key={id}>
          <h4 id={`title-${id}`}>{title}</h4>
          <ItemActions
            page={libraryPage}
            item={{ kind: "role", id }}
            nameId={`title-${id}`}
            canDelete={roles.length > 1}
          />
          {openPart.part?.spot === "delete" && openPart.part.id === id ? (
            <DeleteQuestion
              page={libraryPage}
              part={openPart.part}
              version={version}
              question={t("delete.role", { name: title })}
              confirm={t("delete.confirmRole")}
              isOnlyRole={roles.length === 1}
              remove={(shownVersion) => remove(id, shownVersion)}
            />
          ) : null}
        </div>
      ))}
    </section>
  ));
};

const TestPage = () => {
  const { data } = useQuery(libraryQueryOptions());

  return data === undefined ? null : <TestRoles library={data} />;
};

const button = (name: string) => page.getByRole("button", { name, exact: true });

const question = page.getByRole("group");

const confirm = button("Delete the role");

const refusal = (code: ProblemCode): ApiHttpError => new ApiHttpError(409, { title: "Refused", status: 409, code });

/**
 * Renders the page and opens the question of a role.
 *
 * @param library - The library.
 * @param title - The title of the role.
 * @returns The query client.
 */
const openQuestion = async (library: LibraryResponseDto, title: string) => {
  remove.mockReset();
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library });
  const { queryClient } = await renderScreen(<TestPage />, { path: "/library" });
  await button(`Delete ${title}`).click();
  await expect.element(question).toHaveFocus();
  return queryClient;
};

test("says that the last role cannot be deleted, until the job has another one", async () => {
  const queryClient = await openQuestion(withRoles(role, secondRole), "Senior engineer");
  remove.mockRejectedValue(refusal("LastRole"));
  await applyLibraryMock({ library: withRoles(role) });

  await confirm.click();

  await expect
    .element(question.getByRole("alert"))
    .toHaveTextContent(
      "This is the only role of the job, so it cannot be deleted. Delete the whole job, or add another role first.",
    );
  await expect.element(confirm).toHaveAttribute("aria-disabled", "true");
  await expect.element(confirm).toHaveFocus();
  await expect.element(confirm).toHaveAccessibleDescription(/^This is the only role/u);
  await confirm.click({ force: true });
  expect(remove).toHaveBeenCalledOnce();
  await applyLibraryMock({ library: withRoles(role, secondRole) });
  await queryClient.refetchQueries();

  await expect.element(confirm).toHaveAttribute("aria-disabled", "false");
  await confirm.click();
  await expect.poll(() => remove.mock.calls.length).toBe(2);
});

test("Keep it gives focus to Edit when the item has no Delete any more", async () => {
  await openQuestion(withRoles(role, secondRole), "Senior engineer");
  remove.mockRejectedValue(refusal("LastRole"));
  await applyLibraryMock({ library: withRoles(role) });
  await confirm.click();
  await expect.element(question.getByRole("alert")).toBeVisible();
  await expect.element(button("Delete Senior engineer")).not.toBeInTheDocument();

  await button("Keep it").click();

  await expect.element(button("Edit Senior engineer")).toHaveFocus();
  await expect.element(question).not.toBeInTheDocument();
});

test("a last role that is gone by then ends as a good deletion, with focus on the company", async () => {
  await openQuestion(withRoles(role, secondRole), "Senior engineer");
  remove.mockRejectedValue(refusal("LastRole"));
  await applyLibraryMock({ library: withRoles(secondRole) });

  await confirm.click();

  await expect.element(page.getByRole("heading", { name: "Example Works", exact: true })).toHaveFocus();
  await expect.element(page.getByRole("status")).toHaveTextContent("Deleted.");
});

test("two presses on the red button in one moment delete once, and the page waits", async () => {
  await openQuestion(withRoles(role, secondRole), "Engineer");
  const element = confirm.element() as HTMLElement;
  remove.mockReturnValue(new Promise(() => undefined));

  element.click();
  element.click();

  await expect.element(question).toHaveAttribute("aria-busy", "true");
  await expect.element(button("Edit Engineer")).toHaveAttribute("aria-disabled", "true");
  expect(remove).toHaveBeenCalledExactlyOnceWith(secondRole.id, 1);
});

test.for(["<b>Ada</b>", "{{name}} {{x}}", "$t(page.title)", "&amp; “quoted”"])(
  "shows the name %s in the question as it was typed",
  async (title) => {
    await openQuestion(withRoles({ ...role, title }, secondRole), title);

    await expect
      .element(page.getByRole("group", { name: `Delete “${title}”? You cannot undo this.`, exact: true }))
      .toBeVisible();

    expect(question.element().querySelector("b")).toBeNull();
  },
);

test.for([1280, 320])("wraps a name of 200 characters inside 560 pixels: a window of %i", async (width) => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(width, 800);
  const title = "W".repeat(200);
  await openQuestion(withRoles({ ...role, title }, secondRole), title);

  const group = question.element();
  const widest = Math.max(...[...group.querySelectorAll("*")].map(({ scrollWidth }) => scrollWidth));

  expect(group.getBoundingClientRect().width).toBeLessThanOrEqual(560);
  expect(widest).toBeLessThanOrEqual(Math.ceil(group.getBoundingClientRect().width));
});
