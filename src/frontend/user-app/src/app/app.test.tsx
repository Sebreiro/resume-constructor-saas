import { createMemoryHistory } from "@tanstack/react-router";
import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { App } from "./app";
import { router } from "./router";

test("the app shell renders the sample screen at the root route inside the main landmark", async () => {
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: ["/"] }) });

  const screen = await render(<App />);

  await expect.element(screen.getByRole("main")).toBeVisible();
  await expect.element(screen.getByRole("heading", { name: "Hello, world!" })).toBeVisible();
});

test("the app shell puts the page title at the 16 px top offset and the 24 px gutter in a narrow window", async () => {
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: ["/"] }) });

  const screen = await render(<App />);
  const title = screen.getByRole("heading", { name: "Hello, world!" });
  await expect.element(title).toBeVisible();
  const box = title.element().getBoundingClientRect();

  expect(getComputedStyle(document.body).margin).toBe("0px");
  expect({ top: box.top, left: box.left, width: box.width }).toEqual({ top: 16, left: 24, width: innerWidth - 48 });
});

test("the app shell centres the 1120 px page box and keeps the 24 px gutter below 1168 px", async () => {
  onTestFinished(() => page.viewport(414, 896));
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: ["/"] }) });

  const screen = await render(<App />);
  const title = screen.getByRole("heading", { name: "Hello, world!" });
  await expect.element(title).toBeVisible();

  for (const [width, left, contentWidth] of [
    [1024, 24, 976],
    [1280, 80, 1120],
    [1440, 160, 1120],
  ] as const) {
    await page.viewport(width, 900);
    const main = screen.getByRole("main").element().getBoundingClientRect();
    const box = title.element().getBoundingClientRect();

    expect(main.width).toBe(width);
    expect({ top: box.top, left: box.left, width: box.width }).toEqual({ top: 16, left, width: contentWidth });
  }
});
