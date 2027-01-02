import { expect, test, vi } from "vitest";
import { expectRequestProblem, renderScreen, requestKindCases } from "@/shared/testing";
import { LoadBlock } from "./load-block";
import type { PageLoading } from "./load-block";

const loadingText = "Fetching the recipes…";

const savedText = "The recipe is kept, but the list could not be fetched again.";

/**
 * Renders the block of a page no feature has, after one request that failed.
 *
 * @param loading - What the block knows of the requests, without the number of the failed ones.
 * @returns The page.
 */
const renderBlock = async (loading: Omit<PageLoading, "failedTimes">) => {
  const { screen } = await renderScreen(
    <LoadBlock {...loading} failedTimes={1} loadingText={loadingText} savedText={savedText} />,
    { path: "/library" },
  );

  return screen;
};

test.for(requestKindCases)("a load that failed with the kind $kind shows its text and 'Try again'", async (row) => {
  const onTryAgain = vi.fn<() => void>();
  const screen = await renderBlock({ failure: row.error, isAsking: false, onTryAgain });

  await expectRequestProblem(screen, row);
  await screen.getByRole("button", { name: "Try again", exact: true }).click();

  expect(screen.getByRole("status").element().textContent).toBe("");
  expect(onTryAgain).toHaveBeenCalledOnce();
});

test.for([
  { what: "asks", isAsking: true, role: "status", text: loadingText },
  { what: "failed after a stored change", isAsking: false, role: "alert", text: savedText },
] as const)("shows the text of its page while the page $what", async ({ isAsking, role, text }) => {
  const failure = new Error("No answer");
  const screen = await renderBlock({ failure, isAsking, onTryAgain: vi.fn(), isChangeSaved: true });

  await expect.element(screen.getByRole(role)).toHaveTextContent(text);
  await expect.element(screen.getByRole("button", { name: "Try again", exact: true })).toBeVisible();
});
