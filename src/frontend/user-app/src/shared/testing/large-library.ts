import { mockCreatedAt, mockEmptyLibrary } from "@/api";
import type { LibraryResponseDto, ResumeResponseDto } from "@/api";

/**
 * How many lists each long section has, and how many of the items of a list are ticked.
 */
const [roleCount, groupCount, tickedBullets, tickedSkills] = [10, 10, 47, 50];

const some = <Made>(count: number, make: (number: number) => Made): Made[] =>
  Array.from({ length: count }, (_made, at) => make(at + 1));

const idOf = (block: number, number: number): string =>
  `01990000-0000-7000-8${String(block).padStart(3, "0")}-${String(number).padStart(12, "0")}`;

const stored = (block: number, number: number) => ({ id: idOf(block, number), version: 1, createdAt: mockCreatedAt });

const roleOf = (number: number) => ({
  ...stored(200, number),
  title: `Role ${String(number)}`,
  start: "2020-01",
  bullets: some(97, (bullet) => ({
    ...stored(300 + number, bullet),
    runs: [{ text: `Bullet ${String(bullet)} of role ${String(number)}`, bold: false }],
  })),
});

/**
 * For component tests only. A library of 2,000 items: five contacts, five jobs with two roles of 97 bullets each, and
 * ten groups of 100 skills each. The text of every item names it alone, such as "Bullet 97 of role 10", which is the
 * last one of the jobs, and "Skill 100 of group 10", the last one of all.
 */
export const largeLibrary: LibraryResponseDto = {
  ...mockEmptyLibrary,
  profile: { version: 1, fullName: "Iris Falk" },
  contacts: some(5, (number) => ({
    ...stored(1, number),
    type: "Email" as const,
    value: `iris-${String(number)}@example.test`,
  })),
  jobs: some(roleCount / 2, (number) => ({
    ...stored(100, number),
    company: `Company ${String(number)}`,
    roles: [roleOf(2 * number - 1), roleOf(2 * number)],
  })),
  skillGroups: some(groupCount, (number) => ({
    ...stored(400, number),
    name: `Group ${String(number)}`,
    skills: some(100, (skill) => ({
      ...stored(500 + number, skill),
      name: `Skill ${String(skill)} of group ${String(number)}`,
    })),
  })),
};

/**
 * For component tests only. A resume over {@link largeLibrary} in which 1,000 items are ticked and shown: every
 * contact, job, role and group, the first 47 bullets of each role and the first 50 skills of each group.
 */
export const largeResume: ResumeResponseDto = {
  id: idOf(900, 1),
  name: "Everything I did",
  version: 1,
  createdAt: mockCreatedAt,
  revision: 1,
  items: [
    ...largeLibrary.contacts,
    ...largeLibrary.jobs,
    ...largeLibrary.jobs.flatMap(({ roles }) => roles),
    ...largeLibrary.jobs.flatMap(({ roles }) => roles.flatMap(({ bullets }) => bullets.slice(0, tickedBullets))),
    ...largeLibrary.skillGroups,
    ...largeLibrary.skillGroups.flatMap(({ skills }) => skills.slice(0, tickedSkills)),
  ].map(({ id }) => ({ itemId: id, isShown: true })),
  sections: [],
};
