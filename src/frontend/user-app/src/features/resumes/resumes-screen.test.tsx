import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  applyResumesMock,
  libraryReads,
  mockEmptyLibrary,
  mockResumes,
  releaseHeldResumeRequests,
  resumeReads,
  resumesQueryOptions,
  sessionQueryOptions,
} from "@/api";
import type { LibraryMock } from "@/api";
import { expectRequestProblem, expectRetryStaysInPlace, mockedRequestKindCases } from "@/shared/testing";
import { button, expectNames, namesNow, newResume, pageTitle, renderResumes, testResume } from "./resumes-test-page";

const sentence = "Your experience stays whole in your library. A resume is a selection from it.";

const loadingText = "Loading your resumes…";

const emptyText = "No resumes yet. Make one for each kind of job you look for, and tick what it shows.";

const emptyLibraryText =
  "Your library is empty, so a resume has nothing to show yet. Enter your experience there first.";

const names = mockResumes.map(({ name }) => name);

const failed = page.getByRole("alert").filter({ hasText: "The server failed to answer. Try again." });

const libraryLink = page.getByRole("link", { name: "Go to your library", exact: true });

test("the page lists the resumes in the order of the answer, and each name leads to its resume", async () => {
  const resumes = [
    testResume(3, { name: "Architect" }),
    testResume(2, { name: "Lead engineer" }),
    testResume(1, { name: "Architect" }),
  ];

  const { router } = await renderResumes({ resumes });

  await expectNames(["Architect", "Lead engineer", "Architect"]);
  await expect.element(page.getByText(sentence, { exact: true })).toBeVisible();
  const rows = page.getByRole("listitem");
  expect(rows.getByText(/^Made on/u).elements()).toHaveLength(3);
  expect(rows.nth(1).element().textContent).toContain("Made on January 2, 2027, 09:05");
  const links = rows.getByRole("link").elements();
  expect(links.map((link) => link.getAttribute("href"))).toEqual(resumes.map(({ id }) => `/resumes/${id}`));
  expect(libraryReads()).toBe(0);

  await rows.nth(1).getByRole("link").click();

  await expect.poll(() => router.state.location.pathname).toBe(`/resumes/${String(resumes[1]?.id)}`);
});

test("two hundred resumes stand on the page at once, and another one can be asked for", async () => {
  const resumes = Array.from({ length: 200 }, (_, index) =>
    testResume(index + 1, { name: `Resume ${String(index + 1)}`, createdAt: "2027-01-02T10:00:00+00:00" }),
  );

  await renderResumes({ resumes });

  await expectNames(resumes.map(({ name }) => name));
});

test("a name is text, whatever it looks like", async () => {
  const name = `<img src="x" onerror="alert(1)"><b>Lead</b>`;

  const { screen } = await renderResumes({ resumes: [testResume(1, { name })] });

  await expectNames([name]);
  expect(screen.container.querySelectorAll("img, b")).toHaveLength(0);
});

test.for<{ readonly name: string; readonly library: LibraryMock["library"]; readonly text: string }>([
  { name: "items in the library", library: undefined, text: emptyText },
  { name: "an empty library", library: "empty", text: emptyLibraryText },
  {
    name: "a library with a name alone",
    library: { ...mockEmptyLibrary, profile: { version: 1, fullName: "Ada Example" } },
    text: emptyLibraryText,
  },
])("without a resume and with $name the page says what comes first", async ({ library, text }) => {
  await renderResumes(library === undefined ? {} : { library });

  await expect.element(page.getByText(text, { exact: true })).toBeVisible();
  await expect.element(newResume).toBeVisible();
  expect(page.getByRole("list").elements()).toHaveLength(0);
  expect(libraryLink.elements().map((link) => link.getAttribute("href"))).toEqual(
    text === emptyLibraryText ? ["/library"] : [],
  );
  expect({ ...resumeReads(), library: libraryReads() }).toEqual({ list: 1, resume: 0, library: 1 });
});

test("a library that cannot be read is no failure of the page", async () => {
  await renderResumes({ library: "failed" });

  await expect.element(page.getByText(emptyText, { exact: true })).toBeVisible();
  await expect.element(newResume).toBeVisible();
  expect(page.getByRole("alert").elements()).toHaveLength(0);
});

test("while the list loads the title and the sentence are there, and nothing says there is no resume", async () => {
  await renderResumes({ resumes: mockResumes, calls: { listResumes: "loading" } });

  await expect.element(page.getByRole("status").filter({ hasText: loadingText })).toBeVisible();
  await expect.element(pageTitle).toBeVisible();
  await expect.element(page.getByText(sentence, { exact: true })).toBeVisible();
  expect(newResume.elements()).toHaveLength(0);
  expect(page.getByText(emptyText).elements()).toHaveLength(0);

  await expect.poll(() => resumeReads().list).toBe(1);
  releaseHeldResumeRequests();

  await expectNames(names);
});

test("a list of an earlier visit is not shown before the new answer", async () => {
  const { router, queryClient } = await renderResumes({ resumes: mockResumes });
  await expectNames(names);
  await router.navigate({ to: "/account" });
  await expect.element(page.getByText("/account", { exact: true })).toBeVisible();
  expect(queryClient.getQueryData(resumesQueryOptions().queryKey)?.resumes).toHaveLength(2);
  await applyResumesMock({
    resumes: [testResume(1, { name: "Made in another tab" })],
    calls: { listResumes: "loading" },
  });

  await router.navigate({ to: "/resumes" });

  await expect.element(page.getByRole("status").filter({ hasText: loadingText })).toBeVisible();
  expect(namesNow()).toEqual([]);
  expect(newResume.elements()).toHaveLength(0);

  await expect.poll(() => resumeReads().list).toBe(2);
  releaseHeldResumeRequests();

  await expectNames(["Made in another tab"]);
});

test.for(mockedRequestKindCases)("a list that does not load says why: $kind", async (row) => {
  await renderResumes({ resumes: mockResumes, calls: { listResumes: row.answer } });

  await expectRequestProblem(page, row);
  await expect.element(button("Try again")).toBeVisible();
  expect(newResume.elements()).toHaveLength(0);
});

test("the button to try again stays in its place, and after it the title has focus", async () => {
  await renderResumes({ resumes: mockResumes, calls: { listResumes: "failed" } });
  await expect.element(failed).toBeVisible();
  await applyResumesMock({ calls: { listResumes: "loading" } });
  const readsBefore = resumeReads().list;

  await expectRetryStaysInPlace(button("Try again"), loadingText);
  await expect.poll(() => resumeReads().list).toBeGreaterThan(readsBefore);
  releaseHeldResumeRequests();

  await expectNames(names);
  await expect.element(pageTitle).toHaveFocus();
});

test("a session that ended leads to the sign-in page", async () => {
  await renderResumes({ resumes: mockResumes, calls: { listResumes: { late: "NotSignedIn" } } });
  await expect.poll(() => resumeReads().list).toBe(1);
  await applyAccountMock({ session: "signed-out" });

  releaseHeldResumeRequests();

  await expect.element(page.getByText("/sign-in", { exact: true })).toBeVisible();
});

test("a list of another account is not shown under the page of the first one", async () => {
  const second = "Of the second account";
  const { queryClient } = await renderResumes({ resumes: mockResumes, library: "empty" });
  await expectNames(names);
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyLibraryMock({ library: "empty" });
  await applyResumesMock({ resumes: [testResume(1, { name: second })] });
  const accountNow = () => queryClient.getQueryData(sessionQueryOptions().queryKey)?.email;
  const seen: { readonly account: string | null | undefined; readonly shown: readonly (string | null)[] }[] = [];
  const observer = new MutationObserver(() => seen.push({ account: accountNow(), shown: namesNow() }));
  onTestFinished(() => {
    observer.disconnect();
  });
  observer.observe(document.body, { childList: true, subtree: true, characterData: true });

  await queryClient.refetchQueries(resumesQueryOptions());

  await expectNames([second]);
  expect(seen.length).toBeGreaterThan(0);
  expect(seen.filter(({ account, shown }) => account !== "lin@example.test" && shown.includes(second))).toEqual([]);
  expect(seen.filter(({ shown }) => shown.includes(second) && shown.length > 1)).toEqual([]);
});
