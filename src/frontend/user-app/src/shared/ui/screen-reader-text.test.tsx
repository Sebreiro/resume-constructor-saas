import { expect, test } from "vitest";
import { render } from "vitest-browser-react";
import { ScreenReaderText } from "./index";

test("a screen-reader text is in the accessibility tree and takes no room", async () => {
  const screen = await render(
    <>
      <div>Above</div>
      <ScreenReaderText>Saved.</ScreenReaderText>
      <div>Below</div>
    </>,
  );
  const text = screen.getByRole("paragraph");

  await expect.element(text).toHaveTextContent("Saved.");
  const style = getComputedStyle(text.element());
  const box = text.element().getBoundingClientRect();
  const aboveBox = screen.getByText("Above").element().getBoundingClientRect();
  const belowBox = screen.getByText("Below").element().getBoundingClientRect();

  expect([style.position, style.clipPath, style.overflow]).toEqual(["absolute", "inset(50%)", "hidden"]);
  expect([box.width, box.height]).toEqual([1, 1]);
  expect(belowBox.top).toBe(aboveBox.bottom);
});

test("a screen-reader text keeps the role it is given", async () => {
  const screen = await render(
    <ScreenReaderText role="status" id="announcement" className="extra">
      Added.
    </ScreenReaderText>,
  );
  const region = screen.getByRole("status");

  await expect.element(region).toHaveTextContent("Added.");
  await expect.element(region).toHaveAttribute("id", "announcement");
  await expect.element(region).toHaveClass("extra");
  expect(getComputedStyle(region.element()).position).toBe("absolute");
});
