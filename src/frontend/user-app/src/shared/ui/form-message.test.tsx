import { expect, test } from "vitest";
import { render } from "vitest-browser-react";
import type { RenderResult } from "vitest-browser-react";
import { FormMessage } from "./form-message";
import type { FormMessageProps } from "./form-message";

const waitingText = "Sending…";
const doneText = "We sent the e-mail again.";
const problemText = "The request failed. Check your connection and try again.";
const traceIdLine = "Trace ID: 0af7651916cd43dd8448eb211c80319c";

const waiting: FormMessageProps["status"] = { tone: "progress", text: waitingText };
const done: FormMessageProps["status"] = { tone: "success", text: doneText };

const text = "rgb(36, 41, 47)";
const muted = "rgb(85, 93, 104)";
const green = "rgb(24, 118, 58)";
const red = "rgb(192, 48, 61)";

/**
 * Finds the status element of a rendered form message. It is looked up in the DOM, because at rest the element is
 * empty and has no size.
 *
 * @param screen - The rendered form message.
 * @returns The one element with the role `status`.
 */
const statusOf = (screen: RenderResult): Element => {
  const regions = screen.container.querySelectorAll("[role='status']");

  expect(regions).toHaveLength(1);
  return regions[0] ?? screen.container;
};

/**
 * Reads the color of the dot before a message. An element with no dot answers `none`.
 *
 * @param element - The status element or the alert.
 * @returns The CSS `background-color` of the dot, or `none`.
 */
const dotColorOf = (element: Element): string => {
  const dot = getComputedStyle(element, "::before");
  return dot.content === "none" ? "none" : dot.backgroundColor;
};

const topOf = (element: Element): number => element.getBoundingClientRect().top;

const bottomOf = (element: Element): number => element.getBoundingClientRect().bottom;

test("the form message always has one status element", async () => {
  const screen = await render(<FormMessage />);
  const status = statusOf(screen);

  expect(status.textContent).toBe("");
  expect(dotColorOf(status)).toBe("none");
  expect(screen.container.querySelector("[role='alert']")).toBeNull();

  await screen.rerender(<FormMessage problem={{ text: problemText, alertKey: 1 }} />);

  await expect.element(screen.getByRole("alert")).toBeVisible();
  expect(statusOf(screen)).toBe(status);
});

test("a waiting text and a good result are written into the same status element", async () => {
  const screen = await render(<FormMessage />);
  const status = statusOf(screen);

  await screen.rerender(<FormMessage status={waiting} />);

  await expect.element(screen.getByRole("status")).toHaveTextContent(waitingText);
  expect([statusOf(screen) === status, dotColorOf(status)]).toEqual([true, muted]);

  await screen.rerender(<FormMessage status={done} />);

  await expect.element(screen.getByRole("status")).toHaveTextContent(doneText);
  expect([statusOf(screen) === status, dotColorOf(status)]).toEqual([true, green]);
  expect([getComputedStyle(status).color, getComputedStyle(status).fontSize]).toEqual([text, "15px"]);
});

test("a problem is an alert beside the status element", async () => {
  const screen = await render(<FormMessage status={waiting} />);
  const status = statusOf(screen);

  await screen.rerender(<FormMessage problem={{ text: problemText, alertKey: 1 }} />);

  const alert = screen.getByRole("alert");
  await expect.element(alert).toHaveTextContent(problemText);
  expect(screen.container.querySelectorAll("[role='alert']")).toHaveLength(1);
  expect([statusOf(screen) === status, status.textContent, dotColorOf(status)]).toEqual([true, "", "none"]);
  expect(alert.element().parentElement).toBe(status.parentElement);
  expect([dotColorOf(alert.element()), getComputedStyle(alert.element()).color]).toEqual([red, text]);

  await screen.rerender(<FormMessage status={done} problem={{ text: problemText, alertKey: 1 }} />);

  await expect.element(screen.getByRole("alert")).toHaveTextContent(problemText);
  expect(status.textContent).toBe("");
});

test("a new alertKey makes a new alert element", async () => {
  const screen = await render(<FormMessage problem={{ text: problemText, alertKey: 1 }} />);
  const first = screen.getByRole("alert").element();

  await screen.rerender(<FormMessage problem={{ text: problemText, alertKey: 1 }} />);

  expect(screen.getByRole("alert").element()).toBe(first);

  await screen.rerender(<FormMessage problem={{ text: problemText, alertKey: 2 }} />);

  await expect.element(screen.getByRole("alert")).toHaveTextContent(problemText);
  expect([first.isConnected, screen.getByRole("alert").element() === first]).toEqual([false, false]);
  expect(screen.container.querySelectorAll("[role='alert']")).toHaveLength(1);
});

test("the trace id line shows only when it is passed", async () => {
  const screen = await render(<FormMessage problem={{ text: problemText, alertKey: 1 }} />);

  await expect.element(screen.getByRole("alert")).toHaveTextContent(problemText);
  expect(screen.container.textContent).toBe(problemText);

  await screen.rerender(<FormMessage problem={{ text: problemText, alertKey: 1, traceIdLine }} />);

  const line = screen.getByText(traceIdLine);
  await expect.element(line).toBeVisible();
  const alert = screen.getByRole("alert").element();
  const style = getComputedStyle(line.element());

  expect(alert.contains(line.element())).toBe(false);
  expect(alert.textContent).toBe(problemText);
  expect([style.fontSize, style.color]).toEqual(["13px", muted]);
  expect(topOf(line.element()) - bottomOf(alert)).toBeCloseTo(4, 1);
});

test("a waiting text keeps the trace id line of the answer before it in its place, outside the status", async () => {
  const screen = await render(<FormMessage problem={{ text: problemText, alertKey: 1, traceIdLine }} />);
  const line = screen.getByText(traceIdLine);
  await expect.element(line).toBeVisible();
  const before = { element: line.element(), top: topOf(line.element()) };

  await screen.rerender(<FormMessage status={{ tone: "progress", text: problemText, traceIdLine }} />);

  await expect.element(screen.getByRole("status")).toHaveTextContent(problemText);
  expect(statusOf(screen).textContent).toBe(problemText);
  expect(line.element()).toBe(before.element);
  expect(topOf(line.element())).toBe(before.top);

  await screen.rerender(<FormMessage status={done} />);

  await expect.element(line).not.toBeInTheDocument();
});

test("at rest the form message takes no room", async () => {
  const screen = await render(
    <>
      <div>Above</div>
      <FormMessage />
      <div>Below</div>
    </>,
  );
  const block = statusOf(screen).parentElement ?? screen.container;
  const [above, below] = [screen.getByText("Above").element(), screen.getByText("Below").element()];

  expect(block.getBoundingClientRect().height).toBe(0);
  expect(topOf(below) - bottomOf(above)).toBe(0);
});

test("with a message the form message sits 16 px under what is above it", async () => {
  const screen = await render(
    <>
      <div>Above</div>
      <FormMessage status={waiting} />
    </>,
  );
  const above = screen.getByText("Above").element();

  await expect.element(screen.getByRole("status")).toHaveTextContent(waitingText);
  expect(topOf(statusOf(screen)) - bottomOf(above)).toBeCloseTo(16, 1);

  await screen.rerender(
    <>
      <div>Above</div>
      <FormMessage problem={{ text: problemText, alertKey: 1 }} />
    </>,
  );

  await expect.element(screen.getByRole("alert")).toBeVisible();
  expect(topOf(screen.getByRole("alert").element()) - bottomOf(above)).toBeCloseTo(16, 1);
});
