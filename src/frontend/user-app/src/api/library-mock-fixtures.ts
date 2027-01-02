import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";

/**
 * For component tests only. The moment at which every item of a mocked library was made, as the server writes it.
 */
export const mockCreatedAt = "2027-01-02T08:30:00+00:00";

const libraryId = "01980000-0000-7000-8000-000000000001";

/**
 * For component tests only. The library of the `signed-in` session while nothing was added to it.
 */
export const mockEmptyLibrary: LibraryResponseDto = {
  libraryId,
  profile: null,
  contacts: [],
  jobs: [],
  summaries: [],
  education: [],
  skillGroups: [],
  spokenLanguages: [],
  projects: [],
  certifications: [],
  customSections: [],
};

/**
 * For component tests only. A library of the `signed-in` session with an item of every kind. The person, every name
 * and every address are invented. No text is a part of another one, so a test finds each item by its text.
 */
export const mockFilledLibrary: LibraryResponseDto = {
  libraryId,
  profile: { version: 1, fullName: "Ada Pérez", location: "Lisbon" },
  contacts: [
    {
      id: "01980000-0000-7000-8000-000000000011",
      version: 1,
      createdAt: mockCreatedAt,
      type: "Email",
      value: "ada@example.test",
      label: null,
    },
    {
      id: "01980000-0000-7000-8000-000000000012",
      version: 1,
      createdAt: mockCreatedAt,
      type: "Other",
      value: "https://ada.example.test/talks",
      label: "Talks",
    },
  ],
  jobs: [
    {
      id: "01980000-0000-7000-8000-000000000021",
      version: 1,
      createdAt: mockCreatedAt,
      company: "Example Works",
      description: "A maker of everything",
      roles: [
        {
          id: "01980000-0000-7000-8000-000000000031",
          version: 1,
          createdAt: mockCreatedAt,
          title: "Senior engineer",
          start: "2021-03",
          end: null,
          location: "Lisbon",
          bullets: [
            {
              id: "01980000-0000-7000-8000-000000000041",
              version: 1,
              createdAt: mockCreatedAt,
              runs: [
                { text: "Cut the build time by ", bold: false, link: null },
                { text: "half", bold: true, link: null },
              ],
            },
          ],
        },
      ],
    },
  ],
  summaries: [
    {
      id: "01980000-0000-7000-8000-000000000051",
      version: 1,
      createdAt: mockCreatedAt,
      label: "For platform teams",
      runs: [
        { text: "Keeps large systems ", bold: false, link: null },
        { text: "calm", bold: true, link: null },
      ],
    },
    {
      id: "01980000-0000-7000-8000-000000000052",
      version: 1,
      createdAt: mockCreatedAt,
      label: null,
      runs: [{ text: "Explains hard things in plain words", bold: false, link: null }],
    },
  ],
  education: [
    {
      id: "01980000-0000-7000-8000-000000000061",
      version: 1,
      createdAt: mockCreatedAt,
      qualification: "Diploma in Measuring",
      institution: "Example Academy",
      location: "Porto",
      start: "2012-09",
      end: "2016",
      runs: [{ text: "Wrote about slow clocks", bold: false, link: null }],
    },
  ],
  skillGroups: [
    {
      id: "01980000-0000-7000-8000-0000000000a1",
      version: 1,
      createdAt: mockCreatedAt,
      name: "Workshop tools",
      skills: [
        { id: "01980000-0000-7000-8000-0000000000b1", version: 1, createdAt: mockCreatedAt, name: "Soldering" },
        { id: "01980000-0000-7000-8000-0000000000b2", version: 1, createdAt: mockCreatedAt, name: "Woodcarving" },
      ],
    },
  ],
  spokenLanguages: [
    {
      id: "01980000-0000-7000-8000-000000000071",
      version: 1,
      createdAt: mockCreatedAt,
      name: "Portuguese",
      level: "B2",
    },
  ],
  projects: [
    {
      id: "01980000-0000-7000-8000-000000000081",
      version: 1,
      createdAt: mockCreatedAt,
      name: "Garden planner",
      link: "https://garden.example.test/plan",
      start: "2020",
      end: null,
      runs: [{ text: "Tells when to sow", bold: false, link: null }],
    },
  ],
  certifications: [
    {
      id: "01980000-0000-7000-8000-000000000091",
      version: 1,
      createdAt: mockCreatedAt,
      name: "Certificate of Care",
      issuer: "Example Board",
      issued: "2022-05",
      expires: "2025-05",
      link: "https://board.example.test/check",
    },
  ],
  customSections: [
    {
      id: "01980000-0000-7000-8000-0000000000c1",
      version: 1,
      createdAt: mockCreatedAt,
      title: "Community work",
      items: [
        {
          id: "01980000-0000-7000-8000-0000000000d1",
          version: 1,
          createdAt: mockCreatedAt,
          title: "Repair evening",
          subtitle: "Example Hall",
          start: "2018-04",
          end: "2019",
          runs: [{ text: "Mended forty lamps", bold: false, link: null }],
        },
      ],
    },
  ],
};
