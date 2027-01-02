import type { LibraryResponseDto } from "@/api";
import type { FixedSectionName, ResolvedResume } from "@/shared/resume";

const itemId = (end: string): string => `01990000-0000-7000-8000-0000000000${end}`;

const stored = { version: 1, createdAt: "2026-11-03T09:15:00+00:00" };

const addedLater = { version: 1, createdAt: "2026-12-20T18:40:00.25+00:00" };

/**
 * For component tests only. A full library: two items or more of each of the thirteen kinds, with every field filled
 * in one of them and every field that may be empty left empty in another. One bullet was made after
 * {@link fullResume}. The person, the firms and the texts are invented.
 *
 * Together with {@link fullResume} and {@link fullResolvedResume} it is what later phases are tested with: they draw,
 * store and compare it. A change here is a change of their tests.
 */
export const resumeLibrary: LibraryResponseDto = {
  libraryId: itemId("01"),
  profile: { version: 1, fullName: "Ines Halloran", location: "Ghent" },
  contacts: [
    { ...stored, id: itemId("11"), type: "Email", value: "ines@example.test", label: null },
    { ...stored, id: itemId("12"), type: "Phone", value: "+44 1632 960123", label: null },
    { ...stored, id: itemId("13"), type: "GitHub", value: "https://code.example.test/ines", label: null },
    { ...stored, id: itemId("14"), type: "Other", value: "https://talks.example.test/ines", label: "Talks" },
    { ...stored, id: itemId("15"), type: "LinkedIn", value: "https://people.example.test/ines", label: null },
    { ...stored, id: itemId("16"), type: "Website", value: "https://ines.example.test", label: null },
  ],
  summaries: [
    {
      ...stored,
      id: itemId("21"),
      label: "For platform teams",
      runs: [
        { text: "Builds systems that ", bold: false, link: null },
        { text: "keep running", bold: true, link: null },
        { text: " when a harbour is at its busiest.", bold: false, link: null },
      ],
    },
    {
      ...stored,
      id: itemId("22"),
      label: null,
      runs: [{ text: "Writes short documents that people finish reading.", bold: false, link: null }],
    },
    {
      ...stored,
      id: itemId("23"),
      label: "For small firms",
      runs: [{ text: "Does a little of everything.", bold: false, link: null }],
    },
  ],
  jobs: [
    {
      ...stored,
      id: itemId("31"),
      company: "Example Harbour Systems",
      description: "Planning software for ports",
      roles: [
        {
          ...stored,
          id: itemId("41"),
          title: "Lead engineer",
          start: "2021-03",
          end: null,
          location: "Ghent",
          bullets: [
            {
              ...stored,
              id: itemId("51"),
              runs: [
                { text: "Cut the waiting time of ships by ", bold: false, link: null },
                { text: "a third", bold: true, link: null },
                { text: ", as the ", bold: false, link: null },
                { text: "tide report", bold: false, link: "https://tides.example.test/report" },
                { text: " shows.", bold: false, link: null },
              ],
            },
            { ...stored, id: itemId("52"), runs: [{ text: "Led a team of four.", bold: false, link: null }] },
            {
              ...addedLater,
              id: itemId("53"),
              runs: [{ text: "Moved the berth plan to a new service.", bold: false, link: null }],
            },
          ],
        },
        {
          ...stored,
          id: itemId("42"),
          title: "Engineer",
          start: "2018-09",
          end: "2021-02",
          location: null,
          bullets: [
            { ...stored, id: itemId("54"), runs: [{ text: "Kept the build green.", bold: false, link: null }] },
          ],
        },
      ],
    },
    {
      ...stored,
      id: itemId("32"),
      company: "Example Lantern Works",
      description: null,
      roles: [
        {
          ...stored,
          id: itemId("43"),
          title: "Junior developer",
          start: "2015",
          end: "2018-08",
          location: "Bruges",
          bullets: [
            { ...stored, id: itemId("55"), runs: [{ text: "Wrote the stock list.", bold: false, link: null }] },
          ],
        },
      ],
    },
    {
      ...stored,
      id: itemId("33"),
      company: "Example Corner Bakery",
      description: null,
      roles: [
        {
          ...stored,
          id: itemId("44"),
          title: "Weekend help",
          start: "2012-04",
          end: "2013-06",
          location: null,
          bullets: [
            { ...stored, id: itemId("56"), runs: [{ text: "Opened the shop at five.", bold: false, link: null }] },
          ],
        },
      ],
    },
  ],
  education: [
    {
      ...stored,
      id: itemId("61"),
      qualification: "Master of Applied Computing",
      institution: "Example University",
      location: "Leuven",
      start: "2013",
      end: "2015-06",
      runs: [{ text: "Thesis on tide tables.", bold: false, link: null }],
    },
    {
      ...stored,
      id: itemId("62"),
      qualification: "Evening course in bookkeeping",
      institution: "Example Night School",
      location: null,
      start: null,
      end: null,
      runs: null,
    },
  ],
  skillGroups: [
    {
      ...stored,
      id: itemId("71"),
      name: "Tools",
      skills: [
        { ...stored, id: itemId("81"), name: "TypeScript" },
        { ...stored, id: itemId("82"), name: "Fortran" },
        { ...stored, id: itemId("83"), name: "PostgreSQL" },
      ],
    },
    {
      ...stored,
      id: itemId("72"),
      name: "Ways of working",
      skills: [{ ...stored, id: itemId("84"), name: "Pair programming" }],
    },
    {
      ...stored,
      id: itemId("73"),
      name: "Crafts",
      skills: [{ ...stored, id: itemId("85"), name: "Bookbinding" }],
    },
  ],
  spokenLanguages: [
    { ...stored, id: itemId("91"), name: "Dutch", level: "Native" },
    { ...stored, id: itemId("92"), name: "English", level: "C1" },
    { ...stored, id: itemId("93"), name: "Danish", level: "A2" },
  ],
  projects: [
    {
      ...stored,
      id: itemId("a1"),
      name: "Open tide tables",
      link: "https://tides.example.test",
      start: "2019-05",
      end: "2020",
      runs: [{ text: "Tides of forty ports in one file.", bold: false, link: null }],
    },
    { ...stored, id: itemId("a2"), name: "Kite log", link: null, start: null, end: null, runs: null },
  ],
  certifications: [
    {
      ...stored,
      id: itemId("b1"),
      name: "Certified Port Planner",
      issuer: "Example Harbour Board",
      issued: "2022-05",
      expires: "2027-05",
      link: "https://board.example.test/check/4711",
    },
    { ...stored, id: itemId("b2"), name: "First aid", issuer: null, issued: null, expires: null, link: null },
  ],
  customSections: [
    {
      ...stored,
      id: itemId("c1"),
      title: "Volunteering",
      items: [
        {
          ...stored,
          id: itemId("d1"),
          title: "Repair evenings",
          subtitle: "Example Hall",
          start: "2018-04",
          end: "2019",
          runs: [{ text: "Mended forty lamps.", bold: false, link: null }],
        },
        { ...stored, id: itemId("d2"), title: "Beach clean-up", subtitle: null, start: null, end: null, runs: null },
      ],
    },
    {
      ...stored,
      id: itemId("c2"),
      title: "Prizes",
      items: [
        { ...stored, id: itemId("d3"), title: "Lantern prize", subtitle: null, start: "2017", end: null, runs: null },
      ],
    },
    {
      ...stored,
      id: itemId("c3"),
      title: "Reading",
      items: [
        { ...stored, id: itemId("d4"), title: "Sea stories", subtitle: null, start: null, end: null, runs: null },
      ],
    },
  ],
};

/**
 * A stored resume with every member of the answer of the server.
 */
export interface StoredResume {
  readonly id: string;
  readonly name: string;
  readonly version: number;
  readonly createdAt: string;
  readonly revision: number;
  readonly items: { itemId: string; isShown?: boolean; position?: number }[];
  readonly sections: { section: FixedSectionName; position: number }[];
}

/**
 * For component tests only. A full resume over {@link resumeLibrary}. It has every state of a tick, an order of its
 * own for the contacts and for the bullets of one role, and an order of its own for the sections, in which one own
 * section has no place. It also holds what a resolver has to leave out: the id of an item that is not in the library,
 * a ticked skill in a group that is not ticked, a ticked job and a ticked own section with nothing shown under them.
 * Its rows are in no order.
 */
export const fullResume: StoredResume = {
  id: itemId("e1"),
  name: "Lead engineer, ports",
  version: 2,
  createdAt: "2026-12-01T10:00:00+00:00",
  revision: 17,
  items: [
    { itemId: itemId("16"), isShown: false, position: 6 },
    { itemId: itemId("51"), isShown: true, position: 2 },
    { itemId: itemId("52"), isShown: true, position: 1 },
    { itemId: itemId("f1"), isShown: true, position: 1 },
    { itemId: itemId("22"), isShown: true },
    { itemId: itemId("21"), isShown: true },
    { itemId: itemId("23"), isShown: false },
    { itemId: itemId("11"), isShown: true, position: 2 },
    { itemId: itemId("12"), isShown: true, position: 1 },
    { itemId: itemId("13"), position: 5 },
    { itemId: itemId("14"), isShown: true, position: 3 },
    { itemId: itemId("15"), isShown: true, position: 4 },
    { itemId: itemId("31"), isShown: true },
    { itemId: itemId("41"), isShown: true },
    { itemId: itemId("42"), isShown: true },
    { itemId: itemId("54"), isShown: false },
    { itemId: itemId("32"), isShown: true },
    { itemId: itemId("43"), isShown: true },
    { itemId: itemId("55"), isShown: true },
    { itemId: itemId("33"), isShown: true },
    { itemId: itemId("56"), isShown: true },
    { itemId: itemId("61"), isShown: true },
    { itemId: itemId("62"), isShown: true },
    { itemId: itemId("71"), isShown: true },
    { itemId: itemId("81"), isShown: true },
    { itemId: itemId("83"), isShown: true },
    { itemId: itemId("72"), isShown: true },
    { itemId: itemId("84"), isShown: true },
    { itemId: itemId("73"), isShown: false },
    { itemId: itemId("85"), isShown: true },
    { itemId: itemId("92"), isShown: true },
    { itemId: itemId("91"), isShown: true },
    { itemId: itemId("a1"), isShown: true },
    { itemId: itemId("a2"), isShown: true },
    { itemId: itemId("b1"), isShown: true },
    { itemId: itemId("b2"), isShown: true },
    { itemId: itemId("c1"), isShown: true, position: 3 },
    { itemId: itemId("d1"), isShown: true },
    { itemId: itemId("d2"), isShown: true },
    { itemId: itemId("c2"), isShown: true },
    { itemId: itemId("d3"), isShown: true },
    { itemId: itemId("c3"), isShown: true, position: 6 },
  ],
  sections: [
    { section: "Summaries", position: 2 },
    { section: "WorkExperience", position: 1 },
    { section: "Education", position: 5 },
    { section: "Skills", position: 4 },
    { section: "Languages", position: 7 },
    { section: "Projects", position: 9 },
    { section: "Certifications", position: 8 },
  ],
};

/**
 * For component tests only. What {@link fullResume} shows of {@link resumeLibrary}. It is written out by hand and not
 * computed, so it is the word on what the resolver has to give.
 */
export const fullResolvedResume: ResolvedResume = {
  format: 1,
  head: {
    name: "Ines Halloran",
    location: "Ghent",
    contacts: [
      { id: itemId("12"), type: "Phone", value: "+44 1632 960123" },
      { id: itemId("11"), type: "Email", value: "ines@example.test" },
      { id: itemId("14"), type: "Other", value: "https://talks.example.test/ines", label: "Talks" },
      { id: itemId("15"), type: "LinkedIn", value: "https://people.example.test/ines" },
    ],
  },
  sections: [
    {
      kind: "WorkExperience",
      items: [
        {
          id: itemId("31"),
          company: "Example Harbour Systems",
          description: "Planning software for ports",
          roles: [
            {
              id: itemId("41"),
              title: "Lead engineer",
              start: "2021-03",
              location: "Ghent",
              bullets: [
                { id: itemId("52"), runs: [{ text: "Led a team of four.", bold: false }] },
                {
                  id: itemId("51"),
                  runs: [
                    { text: "Cut the waiting time of ships by ", bold: false },
                    { text: "a third", bold: true },
                    { text: ", as the ", bold: false },
                    { text: "tide report", bold: false, link: "https://tides.example.test/report" },
                    { text: " shows.", bold: false },
                  ],
                },
              ],
            },
            { id: itemId("42"), title: "Engineer", start: "2018-09", end: "2021-02", bullets: [] },
          ],
        },
        {
          id: itemId("32"),
          company: "Example Lantern Works",
          roles: [
            {
              id: itemId("43"),
              title: "Junior developer",
              start: "2015",
              end: "2018-08",
              location: "Bruges",
              bullets: [{ id: itemId("55"), runs: [{ text: "Wrote the stock list.", bold: false }] }],
            },
          ],
        },
      ],
    },
    {
      kind: "Summaries",
      items: [
        {
          id: itemId("21"),
          runs: [
            { text: "Builds systems that ", bold: false },
            { text: "keep running", bold: true },
            { text: " when a harbour is at its busiest.", bold: false },
          ],
        },
        { id: itemId("22"), runs: [{ text: "Writes short documents that people finish reading.", bold: false }] },
      ],
    },
    {
      kind: "Own",
      id: itemId("c1"),
      title: "Volunteering",
      items: [
        {
          id: itemId("d1"),
          title: "Repair evenings",
          subtitle: "Example Hall",
          start: "2018-04",
          end: "2019",
          runs: [{ text: "Mended forty lamps.", bold: false }],
        },
        { id: itemId("d2"), title: "Beach clean-up" },
      ],
    },
    {
      kind: "Skills",
      items: [
        {
          id: itemId("71"),
          name: "Tools",
          skills: [
            { id: itemId("81"), name: "TypeScript" },
            { id: itemId("83"), name: "PostgreSQL" },
          ],
        },
        { id: itemId("72"), name: "Ways of working", skills: [{ id: itemId("84"), name: "Pair programming" }] },
      ],
    },
    {
      kind: "Education",
      items: [
        {
          id: itemId("61"),
          qualification: "Master of Applied Computing",
          institution: "Example University",
          location: "Leuven",
          start: "2013",
          end: "2015-06",
          runs: [{ text: "Thesis on tide tables.", bold: false }],
        },
        { id: itemId("62"), qualification: "Evening course in bookkeeping", institution: "Example Night School" },
      ],
    },
    {
      kind: "Languages",
      items: [
        { id: itemId("91"), name: "Dutch", level: "Native" },
        { id: itemId("92"), name: "English", level: "C1" },
      ],
    },
    {
      kind: "Certifications",
      items: [
        {
          id: itemId("b1"),
          name: "Certified Port Planner",
          issuer: "Example Harbour Board",
          issued: "2022-05",
          expires: "2027-05",
          link: "https://board.example.test/check/4711",
        },
        { id: itemId("b2"), name: "First aid" },
      ],
    },
    {
      kind: "Projects",
      items: [
        {
          id: itemId("a1"),
          name: "Open tide tables",
          link: "https://tides.example.test",
          start: "2019-05",
          end: "2020",
          runs: [{ text: "Tides of forty ports in one file.", bold: false }],
        },
        { id: itemId("a2"), name: "Kite log" },
      ],
    },
    {
      kind: "Own",
      id: itemId("c2"),
      title: "Prizes",
      items: [{ id: itemId("d3"), title: "Lantern prize", start: "2017" }],
    },
  ],
};
