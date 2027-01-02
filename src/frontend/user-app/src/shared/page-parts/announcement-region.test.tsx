import { Profiler } from "react";
import { expect, test, vi } from "vitest";
import { page } from "vitest/browser";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { AnnouncementRegion, useAnnouncement } from "./announcement-region";
import type { AnnouncementRegionProps } from "./announcement-region";

/**
 * Is called each time the part of the test page beside the region is drawn.
 */
const onDrawn = vi.fn();

/**
 * What a test gives the page: the text a press on "Press" announces, and the presses that empty the region.
 */
interface TestPageProps extends Pick<AnnouncementRegionProps, "emptiesOn"> {
  readonly text: string;
}

/**
 * A page with one button that announces a text a moment after the press, as a change does when its answer is there, and
 * two that announce nothing.
 */
const TestPage = ({ text, emptiesOn }: TestPageProps) => {
  const announcement = useAnnouncement();

  return (
    <>
      <AnnouncementRegion announceRef={announcement.announceRef} emptiesOn={emptiesOn} />
      <button
        type="button"
        onClick={() => {
          void waitForArrival().then(() => {
            announcement.announce(text);
          });
        }}
      >
        Press
      </button>
      <button type="button">Look</button>
      <button type="button">Done</button>
      <Profiler id="page" onRender={onDrawn}>
        <p>Some text</p>
      </Profiler>
    </>
  );
};

const isAnyButton = (target: Element): boolean => target.closest("button") !== null;

const isDone = (target: Element): boolean => target.closest("button")?.textContent === "Done";

/**
 * Renders the test page and gives the reader of its region.
 *
 * @param text - The text a press announces.
 * @param emptiesOn - The presses that empty the region; any button when absent.
 * @returns The region, and the texts it had since the first render.
 */
const renderRegion = async (text: string, emptiesOn = isAnyButton) => {
  const { screen } = await renderScreen(<TestPage text={text} emptiesOn={emptiesOn} />, { path: "/library" });
  const region = screen.container.querySelector("[role='status']");
  const texts: (string | null | undefined)[] = [region?.textContent];
  new MutationObserver(() => texts.push(region?.textContent)).observe(screen.container, {
    characterData: true,
    childList: true,
    subtree: true,
  });

  return { region, texts };
};

const button = (name: string) => page.getByRole("button", { name, exact: true });

const press = button("Press");

test("is emptied by the next press, so the same text is said twice", async () => {
  const { region, texts } = await renderRegion("Saved.");

  await press.click();
  await expect.poll(() => region?.textContent).toBe("Saved.");
  await page.getByText("Some text", { exact: true }).click();
  expect(region?.textContent).toBe("Saved.");
  await press.click();
  await expect.poll(() => texts).toEqual(["", "Saved.", "", "Saved."]);
});

test("with a rule that names one button, a press on another one leaves the text", async () => {
  const { region, texts } = await renderRegion("Saved.", isDone);
  await press.click();
  await expect.poll(() => region?.textContent).toBe("Saved.");

  await button("Look").click();
  expect(texts).toEqual(["", "Saved."]);
  await button("Done").click();

  await expect.poll(() => texts).toEqual(["", "Saved.", ""]);
});

test("holds a name of 200 characters whole", async () => {
  const text = `${"م".repeat(100)}${"W".repeat(100)}: now 2 of 3.`;
  const { region } = await renderRegion(text);

  await press.click();

  await expect.poll(() => region?.textContent).toBe(text);
  const box = region?.getBoundingClientRect();
  expect([box?.width, box?.height]).toEqual([1, 1]);
});

test("neither a text nor the press that empties it draws the rest of the page again", async () => {
  onDrawn.mockClear();
  const { texts } = await renderRegion("Saved.");
  const drawnAtFirst = onDrawn.mock.calls.length;

  await press.click();
  await expect.poll(() => texts).toEqual(["", "Saved."]);
  await press.click();
  await expect.poll(() => texts).toEqual(["", "Saved.", "", "Saved."]);

  expect(onDrawn).toHaveBeenCalledTimes(drawnAtFirst);
});
