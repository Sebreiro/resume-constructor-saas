import { faker } from "@faker-js/faker";
import { expect, test } from "vitest";
import type { ZodMiniType } from "zod/mini";
import * as accountMocks from "./generated/mocks/account/account.msw";
import * as libraryMocks from "./generated/mocks/library/library.faker";
import * as resumesMocks from "./generated/mocks/resumes/resumes.faker";
import * as serviceStatusMocks from "./generated/mocks/service-status/service-status.faker";
import { BulletResponseDto } from "./generated/model/bullet-response-dto.zod";
import { CertificationResponseDto } from "./generated/model/certification-response-dto.zod";
import { ContactResponseDto } from "./generated/model/contact-response-dto.zod";
import { CustomItemResponseDto } from "./generated/model/custom-item-response-dto.zod";
import { CustomSectionResponseDto } from "./generated/model/custom-section-response-dto.zod";
import { EducationResponseDto } from "./generated/model/education-response-dto.zod";
import { GooglePendingSignUpResponseDto } from "./generated/model/google-pending-sign-up-response-dto.zod";
import { GoogleStartResponseDto } from "./generated/model/google-start-response-dto.zod";
import { JobResponseDto } from "./generated/model/job-response-dto.zod";
import { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import { ProfileResponseDto } from "./generated/model/profile-response-dto.zod";
import { ProjectResponseDto } from "./generated/model/project-response-dto.zod";
import { ResumeResponseDto } from "./generated/model/resume-response-dto.zod";
import { ResumesResponseDto } from "./generated/model/resumes-response-dto.zod";
import { RoleResponseDto } from "./generated/model/role-response-dto.zod";
import { ServiceStatusResponseDto } from "./generated/model/service-status-response-dto.zod";
import { SessionResponseDto } from "./generated/model/session-response-dto.zod";
import { SignInMethodsResponseDto } from "./generated/model/sign-in-methods-response-dto.zod";
import { SkillGroupResponseDto } from "./generated/model/skill-group-response-dto.zod";
import { SkillResponseDto } from "./generated/model/skill-response-dto.zod";
import { SpokenLanguageResponseDto } from "./generated/model/spoken-language-response-dto.zod";
import { SummaryResponseDto } from "./generated/model/summary-response-dto.zod";

const seeds = [1, 2, 3, 17, 42, 1000, 65_535];

const schemaOfMock: Readonly<Record<string, ZodMiniType>> = {
  getAddBulletResponseMock: BulletResponseDto,
  getAddCertificationResponseMock: CertificationResponseDto,
  getAddContactResponseMock: ContactResponseDto,
  getAddCustomItemResponseMock: CustomItemResponseDto,
  getAddCustomSectionResponseMock: CustomSectionResponseDto,
  getAddEducationResponseMock: EducationResponseDto,
  getAddJobResponseMock: JobResponseDto,
  getAddProjectResponseMock: ProjectResponseDto,
  getAddRoleResponseMock: RoleResponseDto,
  getAddSkillGroupResponseMock: SkillGroupResponseDto,
  getAddSkillResponseMock: SkillResponseDto,
  getAddSpokenLanguageResponseMock: SpokenLanguageResponseDto,
  getAddSummaryResponseMock: SummaryResponseDto,
  getCreateResumeResponseMock: ResumeResponseDto,
  getEditBulletResponseMock: BulletResponseDto,
  getEditCertificationResponseMock: CertificationResponseDto,
  getEditContactResponseMock: ContactResponseDto,
  getEditCustomItemResponseMock: CustomItemResponseDto,
  getEditCustomSectionResponseMock: CustomSectionResponseDto,
  getEditEducationResponseMock: EducationResponseDto,
  getEditJobResponseMock: JobResponseDto,
  getEditProjectResponseMock: ProjectResponseDto,
  getEditRoleResponseMock: RoleResponseDto,
  getEditSkillGroupResponseMock: SkillGroupResponseDto,
  getEditSkillResponseMock: SkillResponseDto,
  getEditSpokenLanguageResponseMock: SpokenLanguageResponseDto,
  getEditSummaryResponseMock: SummaryResponseDto,
  getGetGooglePendingSignUpResponseMock: GooglePendingSignUpResponseDto,
  getGetLibraryResponseMock: LibraryResponseDto,
  getGetResumeResponseMock: ResumeResponseDto,
  getGetServiceStatusResponseMock: ServiceStatusResponseDto,
  getGetSessionResponseMock: SessionResponseDto,
  getGetSignInMethodsResponseMock: SignInMethodsResponseDto,
  getGoogleStartResponseMock: GoogleStartResponseDto,
  getListResumesResponseMock: ResumesResponseDto,
  getOrderResumeItemsResponseMock: ResumeResponseDto,
  getOrderResumeSectionsResponseMock: ResumeResponseDto,
  getRenameResumeResponseMock: ResumeResponseDto,
  getSaveProfileResponseMock: ProfileResponseDto,
  getShowResumeItemsResponseMock: ResumeResponseDto,
};

const mockModules: readonly Readonly<Record<string, () => unknown>>[] = [
  accountMocks,
  libraryMocks,
  resumesMocks,
  serviceStatusMocks,
];

const mockFactories = mockModules
  .flatMap((mockModule) => Object.entries(mockModule))
  .filter(([name]) => name.endsWith("ResponseMock"));

test("every generated mock factory has a schema to check against", () => {
  expect(mockFactories.map(([name]) => name).sort()).toEqual(Object.keys(schemaOfMock).sort());
});

test("every generated mock passes its own Zod schema", () => {
  const failures = mockFactories.flatMap(([name, factory]) =>
    seeds.flatMap((seed) => {
      faker.seed(seed);
      const result = schemaOfMock[name]?.safeParse(factory());
      return result?.success === true ? [] : [`${name} with seed ${String(seed)}`];
    }),
  );

  expect(failures).toEqual([]);
});
