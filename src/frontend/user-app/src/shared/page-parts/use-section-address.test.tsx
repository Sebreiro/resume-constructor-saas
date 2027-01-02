import { RouterProvider, createBrowserHistory, createRootRoute, createRouter } from "@tanstack/react-router";
import { useEffect, useState } from "react";
import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { waitForArrival } from "@/shared/testing";
import { useSectionAddress } from "./use-section-address";

/**
 * A travel diary, which no feature has: its days stand one under the other, and the user adds one.
 */
const Diary = () => {
  const [days, setDays] = useState(["monday", "tuesday", "wednesday"]);
  const openAtSection = useSectionAddress({ path: "/diary", sections: days.map((id) => ({ id })) });

  useEffect(() => {
    openAtSection();
  }, [openAtSection]);

  return (
    <>
      {days.map((day) => (
        <article key={day} id={day} aria-labelledby={`title-of-${day}`} style={{ minHeight: "150vh" }}>
          <h2 id={`title-of-${day}`} tabIndex={-1}>
            {day}
          </h2>
        </article>
      ))}
      <button
        type="button"
        onClick={() => {
          setDays((before) => [...before, "sunday"]);
        }}
      >
        Add a day
      </button>
    </>
  );
};

/**
 * Opens the diary at an address on the history of the browser. After the test the address of the test page is back.
 *
 * @param address - The address.
 * @returns The router.
 */
const openDiary = async (address: string) => {
  const before = window.location.href;
  window.history.pushState(null, "", address);
  const history = createBrowserHistory();
  onTestFinished(() => {
    history.destroy();
    window.history.replaceState(null, "", before);
  });
  const router = createRouter({ routeTree: createRootRoute({ component: Diary, notFoundComponent: Diary }), history });
  await render(<RouterProvider router={router} />);
  await expect.element(titleOf("monday")).toBeInTheDocument();

  return router;
};

const titleOf = (day: string) => page.getByRole("heading", { name: day, exact: true });

/**
 * Sees that a day stands at the top of the window.
 *
 * @param day - The day.
 */
const expectAtTop = (day: string): Promise<void> =>
  expect.poll(() => Math.abs(document.getElementById(day)?.getBoundingClientRect().top ?? NaN)).toBeLessThan(1);

test("opens a page with a path and a list of its own at the section of the address", async () => {
  await openDiary("/diary#tuesday");

  await expect.element(titleOf("tuesday")).toHaveFocus();
  await expectAtTop("tuesday");
});

test("a name that is not in the list of the page moves nothing", async () => {
  await openDiary("/diary#experience");

  await waitForArrival();

  expect([document.activeElement, window.scrollY]).toEqual([document.body, 0]);
});

test("'Back' goes between two sections of the page and moves no focus", async () => {
  const router = await openDiary("/diary");
  await router.navigate({ to: ".", hash: "wednesday" });
  await expectAtTop("wednesday");
  await router.navigate({ to: ".", hash: "tuesday" });
  await expectAtTop("tuesday");
  titleOf("monday").element().focus({ preventScroll: true });

  window.history.back();

  await expectAtTop("wednesday");
  await expect.element(titleOf("monday")).toHaveFocus();
  window.history.forward();
  await expectAtTop("tuesday");
});

test("a typed address reaches a section that came while the page was open", async () => {
  await openDiary("/diary");
  await page.getByRole("button", { name: "Add a day", exact: true }).click();
  await expect.element(titleOf("sunday")).toBeInTheDocument();

  window.location.hash = "sunday";

  await expect.element(titleOf("sunday")).toHaveFocus();
});
