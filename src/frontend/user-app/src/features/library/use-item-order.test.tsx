import { useQuery } from "@tanstack/react-query";
import { expect, test, vi } from "vitest";
import { page } from "vitest/browser";
import {
  ApiHttpError,
  applyAccountMock,
  applyLibraryMock,
  libraryQueryOptions,
  mockFilledLibrary,
  libraryReads,
} from "@/api";
import type { LibraryResponseDto, ProblemCode } from "@/api";
import { renderScreen } from "@/shared/testing";
import { useAnnouncement } from "./announcement-region";
import { ItemActions } from "./item-actions";
import { MoveProblem } from "./move-problem";
import { useItemOrder } from "./use-item-order";
import type { LibraryPage } from "./use-item-save";
import type { LibraryPlace } from "./use-library-focus";
import { useLibraryPage } from "./use-library-page";

type Job = LibraryResponseDto["jobs"][number];

type Role = Job["roles"][number];

interface NamedItem {
  readonly id: string;
  readonly name: string;
}

interface TestListProps {
  readonly page: LibraryPage;
  readonly list: LibraryPlace;
  readonly items: readonly NamedItem[];
}

const listChangedText =
  "This list was changed in another tab or on another device. It is now shown as it is saved. " +
  "Move the item again if you still want to.";

/**
 * Sends an order of the test page. It stands for the calls of jobs and of roles.
 */
const send = vi.fn<(ids: readonly string[]) => Promise<void>>();

const names = ["Acme", "Example Works", "Northwind", "Lead", "Engineer"] as const;

type Name = (typeof names)[number];

const idOf = (name: Name): string => `01980000-0000-7000-8000-00000000010${String(names.indexOf(name))}`;

const roleOf = (title: Name): Role => ({ id: idOf(title), version: 1, title, start: "2021", bullets: [] });

const jobOf = (company: Name, roles: readonly Name[] = []): Job => {
  return { id: idOf(company), version: 1, company, roles: roles.map(roleOf) };
};

const libraryWith = (...jobs: readonly Job[]): LibraryResponseDto => ({ ...mockFilledLibrary, jobs: [...jobs] });

const stored = libraryWith(jobOf("Acme", ["Lead", "Engineer"]), jobOf("Example Works"));

/**
 * A list of any kind: the name of each item, its move buttons, and the text of a move under it.
 */
const TestList = ({ page: libraryPage, list, items: storedItems }: TestListProps) => {
  const { items, movesOf } = useItemOrder({
    page: libraryPage,
    list,
    items: storedItems,
    send,
    announcementOf: ({ name }, position, total) => `${name}: ${String(position)} of ${String(total)}`,
  });

  return (
    <ul>
      {items.map((item) => (
        <li key={item.id}>
          <span id={`name-${item.id}`}>{item.name}</span>
          <ItemActions
            page={libraryPage}
            item={{ kind: list.kind, id: item.id }}
            nameId={`name-${item.id}`}
            moves={movesOf(item)}
          />
          <MoveProblem page={libraryPage} place={{ spot: "edit", kind: list.kind, id: item.id }} />
        </li>
      ))}
    </ul>
  );
};

/**
 * A page with the list of the jobs, and with the list of the roles of each job under its company.
 */
const TestParts = ({ library }: { readonly library: LibraryResponseDto }) => {
  const { text, announce } = useAnnouncement();
  const libraryPage = useLibraryPage(library, { announce, onSavedNotRead: vi.fn() });
  const { focus, library: shown } = libraryPage;
  const work = { spot: "heading", kind: "job" } as const;

  return (
    <>
      <p role="status">{text}</p>
      <h2 id={focus.idOf(work)} tabIndex={-1}>
        Work experience
      </h2>
      <MoveProblem page={libraryPage} place={work} />
      <TestList
        page={libraryPage}
        list={{ spot: "add", kind: "job" }}
        items={shown.jobs.map(({ id, company }) => ({ id, name: company }))}
      />
      {shown.jobs.map(({ id, company, roles }) => (
        <section key={id}>
          <h3 id={focus.idOf({ ...work, id })} tabIndex={-1}>
            {company}
          </h3>
          <MoveProblem page={libraryPage} place={{ ...work, id }} />
          <TestList
            page={libraryPage}
            list={{ spot: "add", kind: "role", id }}
            items={roles.map((role) => ({ id: role.id, name: role.title }))}
          />
        </section>
      ))}
    </>
  );
};

const TestPage = () => {
  const { data } = useQuery(libraryQueryOptions());

  return data === undefined ? null : <TestParts library={data} />;
};

const button = (name: string) => page.getByRole("button", { name, exact: true });

const heading = (name: string) => page.getByRole("heading", { name, exact: true });

const alert = page.getByRole("alert");

const refusal = (code: ProblemCode): ApiHttpError => new ApiHttpError(409, { title: "Refused", status: 409, code });

/**
 * Renders the page, and gives the end of each move to the test.
 */
const renderLists = async () => {
  const ends: { readonly resolve: () => void; readonly reject: (error: Error) => void }[] = [];
  send.mockReset();
  send.mockImplementation(
    () =>
      new Promise((resolve, reject) => {
        ends.push({ resolve, reject });
      }),
  );
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: stored });
  const { queryClient } = await renderScreen(<TestPage />, { path: "/library" });
  await expect.element(heading("Work experience")).toBeVisible();
  return { ends, queryClient };
};

test("a move of one list leaves the buttons of every other list alone, and both end well", async () => {
  const { ends } = await renderLists();
  const status = page.getByRole("status");

  await button("Move down Acme").click();
  await button("Move up Engineer").click();

  expect(send.mock.calls).toEqual([[[idOf("Example Works"), idOf("Acme")]], [[idOf("Engineer"), idOf("Lead")]]]);
  await applyLibraryMock({ library: libraryWith(jobOf("Example Works"), jobOf("Acme", ["Lead", "Engineer"])) });
  ends[0]?.resolve();
  await expect.element(status).toHaveTextContent("Acme: 2 of 2");
  await expect.element(button("Move up Acme")).toHaveAttribute("aria-disabled", "false");
  await expect.element(button("Move down Engineer")).toHaveAttribute("aria-disabled", "true");
  expect(document.body.textContent).toMatch(/Engineer.*Lead/u);
  await applyLibraryMock({ library: libraryWith(jobOf("Example Works"), jobOf("Acme", ["Engineer", "Lead"])) });
  ends[1]?.resolve();

  await expect.element(status).toHaveTextContent("Engineer: 1 of 2");
  await expect.element(button("Move up Engineer")).toHaveFocus();
  expect(libraryReads()).toBe(3);
});

test("the text of a move stays through a move of another list and leaves with the next one of its own", async () => {
  const { ends } = await renderLists();
  await button("Move down Acme").click();
  ends[0]?.reject(refusal("RateLimited"));
  await expect.element(alert).toHaveTextContent("Too many attempts. Wait a few minutes and try again.");

  await button("Move up Engineer").click();
  await expect.element(alert).toBeVisible();
  await button("Move down Acme").click();

  await expect.element(alert).not.toBeInTheDocument();
});

test.for([
  {
    left: "its job",
    library: libraryWith(jobOf("Acme", ["Lead"]), jobOf("Example Works")),
    under: "Acme",
  },
  { left: "the work experience", library: libraryWith(jobOf("Example Works")), under: "Work experience" },
])(
  "a refused move of a role that is gone says so under the nearest heading that is left: $left",
  async ({ library, under }) => {
    const { ends } = await renderLists();
    await button("Move down Lead").click();
    await expect.element(button("Move down Lead")).toHaveFocus();
    await button("Move up Engineer").click({ force: true });
    await applyLibraryMock({ library: { ...library, jobs: library.jobs.map((job) => ({ ...job, roles: [] })) } });

    ends[0]?.reject(refusal("NotFound"));

    await expect.element(alert).toHaveTextContent(listChangedText);
    await expect.element(heading(under)).toHaveFocus();
    const above = heading(under).element().nextElementSibling;
    expect(above?.contains(alert.element())).toBe(true);
    expect(send).toHaveBeenCalledOnce();
  },
);

test("focus on something else stays there when the answer of a move moves that in the page", async () => {
  const { ends } = await renderLists();
  await button("Move down Acme").click();
  const [first, second] = [button("Edit Acme"), button("Edit Example Works")];

  for (const edit of [first, second]) {
    (edit.element() as HTMLElement).focus();
    ends.at(-1)?.reject(refusal("RateLimited"));
    await expect.element(alert).toBeVisible();
    await expect.element(edit).toHaveFocus();
    await button("Move down Acme").click();
  }

  expect(send).toHaveBeenCalledTimes(3);
});

test("focus on something else stays there when the item of a refused move is gone", async () => {
  const { ends } = await renderLists();
  await button("Move down Lead").click();
  (button("Edit Example Works").element() as HTMLElement).focus();
  await applyLibraryMock({ library: libraryWith(jobOf("Example Works")) });

  ends[0]?.reject(refusal("NotFound"));

  await expect.element(alert).toHaveTextContent(listChangedText);
  await expect.element(button("Edit Example Works")).toHaveFocus();
});

test("an item that another change brought stands at the end while a move runs", async () => {
  const { ends, queryClient } = await renderLists();
  const jobsNow = () => [...document.querySelectorAll("h2 ~ ul > li > span")].map(({ textContent }) => textContent);
  await button("Move down Acme").click();
  await applyLibraryMock({ library: libraryWith(...stored.jobs, jobOf("Northwind")) });

  await queryClient.refetchQueries();

  await expect.poll(jobsNow).toEqual(["Example Works", "Acme", "Northwind"]);
  ends[0]?.reject(new Error("no answer"));
  await expect.element(alert).toHaveTextContent("The server failed to answer. Try again.");
  expect(jobsNow()).toEqual(["Acme", "Example Works", "Northwind"]);
});
