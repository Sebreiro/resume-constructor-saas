import { expect, test } from "vitest";
import { resolveResume } from "./resolve-resume";
import type { LibraryInput, ResumeInput, ResumeItemInput } from "./resume-types";

const createdAt = "2027-01-02T08:30:00+00:00";

const emptyLibrary: LibraryInput = {
  profile: { fullName: "Iris Falk", location: "Malmo" },
  contacts: [],
  summaries: [],
  jobs: [],
  education: [],
  skillGroups: [],
  spokenLanguages: [],
  projects: [],
  certifications: [],
  customSections: [],
};

const resumeOf = (...items: readonly ResumeItemInput[]): ResumeInput => ({ createdAt, items, sections: [] });

const ticked = (...itemIds: readonly string[]): readonly ResumeItemInput[] =>
  itemIds.map((itemId) => ({ itemId, isShown: true }));

const textOf = (text: string) => [{ text, bold: false }];

const bullet = { id: "bullet", createdAt, runs: textOf("Built a mill") };

const role = { id: "role", createdAt, title: "Miller", start: "2020-01", bullets: [bullet] };

const job = { id: "job", createdAt, company: "Example Mills", roles: [role] };

const workLibrary: LibraryInput = { ...emptyLibrary, jobs: [job] };

test("R-01 a resume that says nothing shows the name and the location only", () => {
  const withoutLocation = { ...workLibrary, profile: { fullName: "Iris Falk", location: null } };

  expect(resolveResume(workLibrary, resumeOf())).toStrictEqual({
    format: 1,
    head: { name: "Iris Falk", location: "Malmo", contacts: [] },
    sections: [],
  });
  expect(resolveResume(withoutLocation, resumeOf()).head).toStrictEqual({ name: "Iris Falk", contacts: [] });
});

test("R-02 an item is shown when it is ticked and every item it stands under is ticked", () => {
  const { sections } = resolveResume(workLibrary, resumeOf(...ticked("job", "role", "bullet")));

  expect(sections).toStrictEqual([
    {
      kind: "WorkExperience",
      items: [
        {
          id: "job",
          company: "Example Mills",
          roles: [
            {
              id: "role",
              title: "Miller",
              start: "2020-01",
              bullets: [{ id: "bullet", runs: textOf("Built a mill") }],
            },
          ],
        },
      ],
    },
  ]);
});

test("R-03 a ticked item under an item that is not ticked is not shown", () => {
  expect(resolveResume(workLibrary, resumeOf(...ticked("role", "bullet"))).sections).toStrictEqual([]);
});

test("R-04 a job without a shown role is left out", () => {
  expect(resolveResume(workLibrary, resumeOf(...ticked("job", "bullet"))).sections).toStrictEqual([]);
});

test("R-05 a role without a shown bullet is shown", () => {
  expect(resolveResume(workLibrary, resumeOf(...ticked("job", "role"))).sections).toMatchObject([
    { kind: "WorkExperience", items: [{ id: "job", roles: [{ id: "role", bullets: [] }] }] },
  ]);
});
