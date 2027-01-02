import type { Page } from "@playwright/test";
import { goToLibrary, signInNewAccount } from "./library.ts";

/**
 * A part of a formatted text in {@link LibraryContent}, as the API takes it.
 */
export interface FilledRun {
  /** The words. */
  readonly text: string;

  /** Whether they are bold. */
  readonly bold: boolean;

  /** The address they link to. */
  readonly link?: string;
}

/**
 * The dates and the text of an item in {@link LibraryContent}, each only when it is given.
 */
interface FilledDatedText {
  /** The start, a year or a year with its month such as "2021-03". */
  readonly start?: string;

  /** The end; the item still goes on when it has a start alone. */
  readonly end?: string;

  /** The text. */
  readonly runs?: readonly FilledRun[];
}

/**
 * A role in {@link LibraryContent}.
 */
export interface FilledRole {
  /** The title. */
  readonly title: string;

  /** The start, a year or a year with its month such as "2021-03". */
  readonly start: string;

  /** The end; the person still works there when absent. */
  readonly end?: string;

  /** The location. */
  readonly location?: string;

  /** The bullets. */
  readonly bullets?: readonly (readonly FilledRun[])[];
}

/**
 * What {@link openFilledLibrary} puts into a library, in the order of the page. A name of the API stands for a kind of
 * contact and for a level.
 */
export interface LibraryContent {
  /** The profile. */
  readonly profile?: { readonly fullName: string; readonly location?: string };

  /** The contacts. */
  readonly contacts?: readonly { readonly type: string; readonly value: string; readonly label?: string }[];

  /** The summaries. */
  readonly summaries?: readonly { readonly label?: string; readonly runs: readonly FilledRun[] }[];

  /** The jobs, each with at least one role. */
  readonly jobs?: readonly {
    readonly company: string;
    readonly description?: string;
    readonly roles: readonly [FilledRole, ...FilledRole[]];
  }[];

  /** The education. */
  readonly education?: readonly (FilledDatedText & {
    readonly qualification: string;
    readonly institution: string;
    readonly location?: string;
  })[];

  /** The groups of skills, each with the names of its skills. */
  readonly skillGroups?: readonly { readonly name: string; readonly skills?: readonly string[] }[];

  /** The languages. */
  readonly languages?: readonly { readonly name: string; readonly level: string }[];

  /** The projects. */
  readonly projects?: readonly (FilledDatedText & { readonly name: string; readonly link?: string })[];

  /** The certifications. */
  readonly certifications?: readonly {
    readonly name: string;
    readonly issuer?: string;
    readonly issued?: string;
    readonly expires?: string;
    readonly link?: string;
  }[];

  /** The sections of the user's own, each with its items. */
  readonly ownSections?: readonly {
    readonly title: string;
    readonly items?: readonly (FilledDatedText & { readonly title: string; readonly subtitle?: string })[];
  }[];
}

/**
 * A request that adds an item: its address after that of the library, or after that of the item it stands under, its
 * body, and the requests that add what stands under it.
 */
interface Addition {
  readonly path: string;
  readonly body: object;
  readonly parts?: readonly Omit<Addition, "parts">[];
}

/**
 * Gives the requests that add what stands in the content, without the profile and the jobs, whose requests differ.
 */
const additionsOf = ({
  contacts = [],
  summaries = [],
  education = [],
  skillGroups = [],
  languages = [],
  projects = [],
  certifications = [],
  ownSections = [],
}: LibraryContent): readonly Addition[] => [
  ...contacts.map((body) => ({ path: "/contacts", body })),
  ...summaries.map((body) => ({ path: "/summaries", body })),
  ...education.map((body) => ({ path: "/education", body })),
  ...skillGroups.map(({ name, skills = [] }) => ({
    path: "/skill-groups",
    body: { name },
    parts: skills.map((skill) => ({ path: "/skills", body: { name: skill } })),
  })),
  ...languages.map((body) => ({ path: "/spoken-languages", body })),
  ...projects.map((body) => ({ path: "/projects", body })),
  ...certifications.map((body) => ({ path: "/certifications", body })),
  ...ownSections.map(({ title, items = [] }) => ({
    path: "/custom-sections",
    body: { title },
    parts: items.map((body) => ({ path: "/items", body })),
  })),
];

/**
 * Makes an account of its own, signs it in, fills its library and opens it. The items are sent by the page with the
 * requests of the app, because a test that looks at a full library does not prove how it was typed.
 *
 * @param page - The page of the test.
 * @param content - What the library holds.
 * @returns The address of the account.
 */
export const openFilledLibrary = async (page: Page, content: LibraryContent): Promise<string> => {
  const address = await signInNewAccount(page);
  const { profile, jobs = [] } = content;
  await page.evaluate(
    async (filled) => {
      const send = async <Answer>(method: string, path: string, body?: object): Promise<Answer> => {
        const answer = await fetch(`/api/library${path}`, {
          method,
          headers: { "Content-Type": "application/json", "X-RC-Request": "1" },
          ...(body === undefined ? {} : { body: JSON.stringify(body) }),
        });
        if (!answer.ok) {
          throw new Error(`${method} ${path} answered ${String(answer.status)}: ${await answer.text()}`);
        }
        return (await answer.json()) as Answer;
      };
      const { libraryId } = await send<{ readonly libraryId: string }>("GET", "");
      if (filled.profile !== undefined) {
        await send("PUT", "/profile", { libraryId, ...filled.profile });
      }
      for (const { path, body, parts = [] } of filled.additions) {
        const { id } = await send<{ readonly id: string }>("POST", path, { libraryId, ...body });
        for (const part of parts) {
          await send("POST", `${path}/${id}${part.path}`, part.body);
        }
      }
      for (const { roles, ...job } of filled.jobs) {
        const [{ bullets: firstBullets = [], ...firstRole }, ...laterRoles] = roles;
        const added = await send<{ readonly id: string; readonly roles: readonly { readonly id: string }[] }>(
          "POST",
          "/jobs",
          { libraryId, ...job, role: firstRole },
        );
        const withBullets = [{ id: added.roles[0]?.id ?? "", bullets: firstBullets }];
        for (const { bullets = [], ...role } of laterRoles) {
          const { id } = await send<{ readonly id: string }>("POST", `/jobs/${added.id}/roles`, role);
          withBullets.push({ id, bullets });
        }
        for (const { id, bullets } of withBullets) {
          for (const runs of bullets) {
            await send("POST", `/roles/${id}/bullets`, { runs });
          }
        }
      }
    },
    { profile, jobs, additions: additionsOf(content) },
  );
  await goToLibrary(page);

  return address;
};
