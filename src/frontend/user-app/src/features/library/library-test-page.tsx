import { useQuery } from "@tanstack/react-query";
import type { ReactElement, ReactNode } from "react";
import { vi } from "vitest";
import { page } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { ApiHttpError, applyAccountMock, applyLibraryMock, libraryQueryOptions } from "@/api";
import type { ContactResponseDto, LibraryMock, LibraryResponseDto, ProblemCode } from "@/api";
import { renderScreen } from "@/shared/testing";
import { useAnnouncement } from "./announcement-region";
import type { LibraryPage } from "./use-item-save";
import { useLibraryPage } from "./use-library-page";

/**
 * An e-mail address of the library. It has the id of the one in the filled library of the mock.
 */
export const testEmail: ContactResponseDto = {
  id: "01980000-0000-7000-8000-000000000011",
  version: 1,
  type: "Email",
  value: "ada@example.test",
};

/**
 * A phone number of the library.
 */
export const testPhone: ContactResponseDto = {
  id: "01980000-0000-7000-8000-000000000013",
  version: 1,
  type: "Phone",
  value: "+351 900 000 000",
};

/**
 * Finds a button by its whole name: its text, and then the item it belongs to.
 *
 * @param name - The name.
 * @returns The button.
 */
export const button = (name: string): Locator => page.getByRole("button", { name, exact: true });

/**
 * Makes the error of a refused change, for a test that stands in for the call.
 *
 * @param code - The problem code of the answer.
 * @returns The error.
 */
export const refusalOf = (code: ProblemCode): ApiHttpError =>
  new ApiHttpError(409, { title: "Refused", status: 409, code });

/**
 * The props of {@link LibraryTestPage}.
 */
export interface LibraryTestPageProps {
  /** Draws the parts of the test with what every part of the page works with. */
  readonly children: (page: LibraryPage) => ReactNode;
}

const TestParts = ({ library, children }: LibraryTestPageProps & { readonly library: LibraryResponseDto }) => {
  const { text, announce } = useAnnouncement();

  return (
    <>
      <p role="status">{text}</p>
      {children(useLibraryPage(library, { announce, onSavedNotRead: vi.fn() }))}
    </>
  );
};

/**
 * A library page with the parts of a test, for a kind of item the real page does not show yet. It has the announcement
 * region, and shows nothing until the library is there.
 *
 * @param props - The parts.
 * @returns The page.
 */
export const LibraryTestPage = ({ children }: LibraryTestPageProps) => {
  const { data } = useQuery(libraryQueryOptions());

  return data === undefined ? null : <TestParts library={data}>{children}</TestParts>;
};

/**
 * Renders a page of the library for a signed-in user.
 *
 * @param ui - The page.
 * @param mock - The state of the library API.
 * @returns What `renderScreen` gives.
 */
export const renderWithLibrary = async (ui: ReactElement, mock: LibraryMock) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock(mock);
  return renderScreen(ui, { path: "/library" });
};
