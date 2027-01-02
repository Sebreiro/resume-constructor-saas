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
 * For component tests only. A library of the `signed-in` session with an item of every kind. The person, the company
 * and every address are invented.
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
  summaries: [],
  education: [],
  skillGroups: [],
  spokenLanguages: [
    {
      id: "01980000-0000-7000-8000-000000000071",
      version: 1,
      createdAt: mockCreatedAt,
      name: "Portuguese",
      level: "B2",
    },
  ],
  projects: [],
  certifications: [],
  customSections: [],
};
