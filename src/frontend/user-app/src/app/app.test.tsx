import { createMemoryHistory } from "@tanstack/react-router";
import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { App } from "./app";
import { router } from "./router";

const renderShellAtRoot = async () => {
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: ["/"] }) });

  const screen = await render(<App />);
  const main = screen.getByRole("main");
  await expect.element(main).toBeVisible();

  return main;
};

const measureChildrenOf = (main: Element) => {
  const mainBox = main.getBoundingClientRect();

  return [...main.children].map((child) => {
    const box = child.getBoundingClientRect();

    return { top: box.top - mainBox.top, left: box.left, width: box.width };
  });
};

test("the app shell renders the main landmark at the root route", async () => {
  const main = await renderShellAtRoot();

  expect(main.getByRole("heading").elements()).toEqual([]);
});

test("the app shell keeps the 16 px top offset and the 24 px gutter in a narrow window", async () => {
  const main = await renderShellAtRoot();

  expect(getComputedStyle(document.body).margin).toBe("0px");
  expect(measureChildrenOf(main.element())).toEqual([{ top: 16, left: 24, width: innerWidth - 48 }]);
});

test("the app shell centres the 1120 px page box and keeps the 24 px gutter below 1168 px", async () => {
  onTestFinished(() => page.viewport(414, 896));
  const main = await renderShellAtRoot();

  for (const [width, left, contentWidth] of [
    [1024, 24, 976],
    [1280, 80, 1120],
    [1440, 160, 1120],
  ] as const) {
    await page.viewport(width, 900);

    expect(main.element().getBoundingClientRect().width).toBe(width);
    expect(measureChildrenOf(main.element())).toEqual([{ top: 16, left, width: contentWidth }]);
  }
});
