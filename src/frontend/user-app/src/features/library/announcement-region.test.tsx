import { Profiler } from "react";
import { expect, test, vi } from "vitest";
import { page } from "vitest/browser";
import { applyAccountMock, applyLibraryMock, libraryReads, releaseHeldLibraryRequests } from "@/api";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { AnnouncementRegion, useAnnouncement } from "./announcement-region";
import { LibraryScreen } from "./library-screen";

/**
 * Is called each time the part of the test page beside the region is drawn.
 */
const onDrawn = vi.fn();

/**
 * A page whose one button announces a text a moment after the press, as a change does when its answer is there.
 */
const TestPage = ({ text }: { readonly text: string }) => {
  const announcement = useAnnouncement();

  return (
    <>
      <AnnouncementRegion announceRef={announcement.announceRef} />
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
      <Profiler id="page" onRender={onDrawn}>
        <p>Some text</p>
      </Profiler>
    </>
  );
};

/**
 * Renders the test page and gives the reader of its region.
 *
 * @param text - The text a press announces.
 * @returns The region, and the texts it had since the first render.
 */
const renderRegion = async (text: string) => {
  const { screen } = await renderScreen(<TestPage text={text} />, { path: "/library" });
  const region = screen.container.querySelector("[role='status']");
  const texts: (string | null | undefined)[] = [region?.textContent];
  new MutationObserver(() => texts.push(region?.textContent)).observe(screen.container, {
    characterData: true,
    childList: true,
    subtree: true,
  });

  return { region, texts };
};

const press = page.getByRole("button", { name: "Press", exact: true });

test("is there and empty from the first render", async () => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: "loading" });
  const { screen } = await renderScreen(<LibraryScreen />, { path: "/library" });
  const title = screen.getByRole("heading", { level: 1 });
  await expect.element(page.getByText("Loading your library…", { exact: true })).toBeVisible();
  const region = title.element().nextElementSibling;

  expect([region?.getAttribute("role"), region?.textContent]).toEqual(["status", ""]);
  await expect.poll(libraryReads).toBe(1);
  releaseHeldLibraryRequests();
  await expect.element(screen.getByRole("heading", { name: "Contacts", exact: true })).toBeVisible();

  expect(title.element().nextElementSibling).toBe(region);
  expect(region?.textContent).toBe("");
});

test("is emptied by the next press, so the same text is said twice", async () => {
  const { region, texts } = await renderRegion("Saved.");

  await press.click();
  await expect.poll(() => region?.textContent).toBe("Saved.");
  await page.getByText("Some text", { exact: true }).click();
  expect(region?.textContent).toBe("Saved.");
  await press.click();
  await expect.poll(() => texts).toEqual(["", "Saved.", "", "Saved."]);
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
  const { region } = await renderRegion("Saved.");
  const drawnAtFirst = onDrawn.mock.calls.length;

  await press.click();
  await expect.poll(() => region?.textContent).toBe("Saved.");
  await press.click();
  await expect.poll(() => region?.textContent).toBe("");

  expect(onDrawn).toHaveBeenCalledTimes(drawnAtFirst);
});
