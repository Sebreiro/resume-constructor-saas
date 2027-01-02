import type { ResumeResponseDto } from "./generated/model/resume-response-dto.zod";

const libraryItem = (end: string): string => `01980000-0000-7000-8000-0000000000${end}`;

/**
 * For component tests only. Two small resumes, the newer one first. The first one shows two contacts and a job of
 * `mockFilledLibrary`, with the contacts in an order of its own. The second one is as it was made.
 */
export const mockResumes: readonly [ResumeResponseDto, ResumeResponseDto] = [
  {
    id: "01980000-0000-7000-8000-000000000a02",
    name: "Lead engineer",
    version: 1,
    createdAt: "2027-01-02T10:15:00+00:00",
    revision: 3,
    items: [
      { itemId: libraryItem("11"), isShown: true, position: 2 },
      { itemId: libraryItem("12"), isShown: true, position: 1 },
      { itemId: libraryItem("21"), isShown: true },
    ],
    sections: [],
  },
  {
    id: "01980000-0000-7000-8000-000000000a01",
    name: "Architect, harbour",
    version: 1,
    createdAt: "2027-01-02T09:00:00+00:00",
    revision: 1,
    items: [],
    sections: [],
  },
];
