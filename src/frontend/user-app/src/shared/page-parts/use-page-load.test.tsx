import { queryOptions } from "@tanstack/react-query";
import { beforeEach, expect, test, vi } from "vitest";
import { applyAccountMock, sessionQueryOptions, userDataKey } from "@/api";
import { PageTitle } from "@/shared/ui";
import { pressByKey, renderScreen, waitForArrival } from "@/shared/testing";
import { LoadBlock } from "./load-block";
import { usePageLoad } from "./use-page-load";

/**
 * An answer of a page no feature has: the jars of a pantry, or its recipe, with the id of its owner.
 */
interface Kept {
  readonly owner: string;
  readonly text: string;
}

const readJars = vi.fn<() => Promise<Kept>>();

const readRecipe = vi.fn<() => Promise<Kept>>();

const readGuide = vi.fn<() => Promise<string>>();

const settings = { staleTime: 0, gcTime: 0, retry: false } as const;

const jarsOptions = queryOptions({ queryKey: [...userDataKey, "jars"], queryFn: () => readJars(), ...settings });

const recipeOptions = queryOptions({ queryKey: [...userDataKey, "recipe"], queryFn: () => readRecipe(), ...settings });

const guideOptions = queryOptions({ queryKey: ["guide"], queryFn: () => readGuide(), ...settings });

const diaryKey = [...userDataKey, "diary"];

const loadingText = "Fetching the pantry…";

const jarsOf = (owner: string): Kept => ({ owner, text: `Jars of ${owner}` });

const recipeOf = (owner: string): Kept => ({ owner, text: `Recipe of ${owner}` });

/**
 * A page that needs the jars and the recipe, and the guide only when the jars are those of a beginner.
 */
const Pantry = ({ isBeginner }: { readonly isBeginner: boolean }) => {
  const { answers, load } = usePageLoad({
    requests: [jarsOptions, recipeOptions, { ...guideOptions, enabled: isBeginner }],
    accountIdOf: (answer) => (typeof answer === "object" ? answer.owner : undefined),
  });

  return (
    <section>
      <PageTitle>Pantry</PageTitle>
      {answers === undefined ? null : <p>{[answers[0].text, answers[1].text, answers[2] ?? "No guide"].join(", ")}</p>}
      {answers !== undefined || load === undefined ? null : <LoadBlock {...load} loadingText={loadingText} />}
    </section>
  );
};

/**
 * Renders the page for a signed-in user.
 *
 * @param isBeginner - Whether the page needs the guide too; not so when absent.
 * @returns The query client, the title, "Try again", and the readers of all texts under the title and of the number of
 * session answers.
 */
const renderPantry = async (isBeginner = false) => {
  await applyAccountMock({ session: "signed-in" });
  const { screen, queryClient } = await renderScreen(<Pantry isBeginner={isBeginner} />, { path: "/library" });

  return {
    queryClient,
    title: screen.getByRole("heading", { level: 1 }),
    tryAgain: screen.getByRole("button", { name: "Try again", exact: true }),
    alert: screen.getByRole("alert"),
    textNow: () => screen.container.querySelector("h1")?.nextElementSibling?.textContent,
    sessionAnswers: () => queryClient.getQueryState(sessionQueryOptions().queryKey)?.dataUpdateCount,
  };
};

/**
 * Makes a request wait for its answer.
 *
 * @param read - The request.
 * @returns The function that answers it.
 */
const hold = <Answer,>(read: { mockReturnValue: (answer: Promise<Answer>) => unknown }) => {
  let answer: (given: Answer) => void = () => undefined;
  read.mockReturnValue(
    new Promise<Answer>((resolve) => {
      answer = resolve;
    }),
  );
  return (given: Answer): void => {
    answer(given);
  };
};

beforeEach(() => {
  readJars.mockReset().mockResolvedValue(jarsOf("Ada"));
  readRecipe.mockReset().mockResolvedValue(recipeOf("Ada"));
  readGuide.mockReset().mockResolvedValue("Guide");
});

test("shows one text until every request has its answer, and sends none that the page does not need", async () => {
  const answerRecipe = hold(readRecipe);
  const { textNow, title } = await renderPantry();
  await expect.element(title).toBeVisible();
  const texts = new Set([textNow()]);

  await expect.poll(() => readJars.mock.calls.length).toBe(1);
  await waitForArrival();
  texts.add(textNow());
  answerRecipe(recipeOf("Ada"));

  await expect.poll(textNow).toBe("Jars of Ada, Recipe of Ada, No guide");
  expect([...texts]).toEqual([loadingText]);
  expect(readGuide).not.toHaveBeenCalled();
  expect(document.activeElement).toBe(document.body);
});

test("waits for a request that the page needs from now on", async () => {
  const answerGuide = hold(readGuide);
  const { textNow } = await renderPantry(true);
  await expect.poll(() => readGuide.mock.calls.length).toBe(1);
  await waitForArrival();
  expect(textNow()).toBe(loadingText);

  answerGuide("Guide");

  await expect.poll(textNow).toBe("Jars of Ada, Recipe of Ada, Guide");
});

test("'Try again' asks only what failed, and focus goes to the title", async () => {
  readRecipe.mockRejectedValue(new Error("No answer"));
  const { textNow, title, tryAgain, alert, sessionAnswers } = await renderPantry();
  await expect.element(alert).toBeVisible();
  const readsBefore = [readJars.mock.calls.length, readRecipe.mock.calls.length];
  readRecipe.mockResolvedValue(recipeOf("Ada"));

  await pressByKey(tryAgain);

  await expect.element(title).toHaveFocus();
  expect(textNow()).toBe("Jars of Ada, Recipe of Ada, No guide");
  expect([readJars.mock.calls.length, readRecipe.mock.calls.length - 1, sessionAnswers()]).toEqual([...readsBefore, 1]);
});

test.for([
  { what: "the first request", read: readJars, other: readRecipe, jars: "Grace", recipe: "Ada" },
  { what: "the second request", read: readRecipe, other: readJars, jars: "Ada", recipe: "Grace" },
])("an answer of another account to $what drops everything and asks the session again", async (row) => {
  const { queryClient, textNow, sessionAnswers } = await renderPantry();
  await expect.poll(textNow).toBe("Jars of Ada, Recipe of Ada, No guide");
  queryClient.setQueryData(diaryKey, "Diary of Ada");
  const shown = new Set<string | null | undefined>();
  const observer = new MutationObserver(() => shown.add(textNow()));
  observer.observe(document.body, { childList: true, characterData: true, subtree: true });
  readJars.mockResolvedValue(jarsOf(row.jars));
  readRecipe.mockResolvedValue(recipeOf(row.recipe));

  await queryClient.refetchQueries({ queryKey: (row.read === readJars ? jarsOptions : recipeOptions).queryKey });
  readJars.mockResolvedValue(jarsOf("Grace"));
  readRecipe.mockResolvedValue(recipeOf("Grace"));

  await expect.poll(textNow).toBe("Jars of Grace, Recipe of Grace, No guide");
  observer.disconnect();
  expect([...shown]).toEqual([loadingText, "Jars of Grace, Recipe of Grace, No guide"]);
  expect(queryClient.getQueryData(diaryKey)).toBeUndefined();
  expect(sessionAnswers()).toBe(2);
});

test("two first answers of two accounts are never shown together", async () => {
  readRecipe.mockResolvedValueOnce(recipeOf("Grace"));
  readJars.mockResolvedValueOnce(jarsOf("Ada")).mockResolvedValue(jarsOf("Grace"));
  readRecipe.mockResolvedValue(recipeOf("Grace"));

  const { textNow, sessionAnswers } = await renderPantry();

  await expect.poll(textNow).toBe("Jars of Grace, Recipe of Grace, No guide");
  expect(sessionAnswers()).toBe(2);
});
