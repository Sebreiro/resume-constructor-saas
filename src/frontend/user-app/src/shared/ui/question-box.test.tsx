import { createRef } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { QuestionBox } from "./question-box";
import type { QuestionBoxProps } from "./question-box";

const question = "Throw this recipe away? You cannot undo this.";

const blockedText = "The last recipe has to stay.";

const group = page.getByRole("group", { name: question, exact: true });

const confirm = page.getByRole("button", { name: "Throw it away", exact: true });

const keep = page.getByRole("button", { name: "Leave it", exact: true });

const answers = { onConfirm: vi.fn(), onKeep: vi.fn() };

/**
 * Renders the question about a recipe.
 *
 * @param props - What is different from a question at rest.
 * @returns How often each of the two functions was called.
 */
const renderQuestion = async (props: Partial<QuestionBoxProps> = {}) => {
  vi.clearAllMocks();
  await render(
    <QuestionBox
      question={question}
      confirm="Throw it away"
      keep="Leave it"
      message={{}}
      messageRef={null}
      isWaiting={false}
      {...answers}
      {...props}
    />,
  );
  return () => [answers.onConfirm.mock.calls.length, answers.onKeep.mock.calls.length];
};

test("is a group named by its text that can take focus, and Tab goes to the red button first", async () => {
  const ref = createRef<HTMLDivElement>();
  await renderQuestion({ ref, id: "recipe-question" });

  ref.current?.focus();

  await expect.element(group).toHaveFocus();
  await expect.element(group).toHaveAttribute("id", "recipe-question");
  await expect.element(group).toHaveAttribute("aria-busy", "false");
  for (const next of [confirm, keep]) {
    await userEvent.tab();
    await expect.element(next).toHaveFocus();
  }
});

test("each button calls its own function", async () => {
  const callsNow = await renderQuestion();

  await confirm.click();
  expect(callsNow()).toEqual([1, 0]);
  await keep.click();

  expect(callsNow()).toEqual([1, 1]);
  await expect.element(confirm).toHaveAttribute("aria-disabled", "false");
  await expect.element(confirm).not.toHaveAttribute("aria-describedby");
});

test("while it waits both buttons are unavailable, call nothing and can have focus", async () => {
  const callsNow = await renderQuestion({
    isWaiting: true,
    message: { status: { tone: "progress", text: "Throwing it away…" } },
  });

  for (const button of [confirm, keep]) {
    await expect.element(button).toHaveAttribute("aria-disabled", "true");
    await button.click({ force: true });
    (button.element() as HTMLElement).focus();
    await expect.element(button).toHaveFocus();
  }

  expect(callsNow()).toEqual([0, 0]);
  await expect.element(group).toHaveAttribute("aria-busy", "true");
  await expect.element(group.getByRole("status")).toHaveTextContent("Throwing it away…");
});

test("a blocked question lets only the red button wait, which its message describes", async () => {
  const callsNow = await renderQuestion({
    isBlocked: true,
    message: { problem: { text: blockedText, alertKey: 1 } },
  });

  await expect.element(confirm).toHaveAttribute("aria-disabled", "true");
  await expect.element(confirm).toHaveAccessibleDescription(blockedText);
  await expect.element(keep).toHaveAttribute("aria-disabled", "false");
  await confirm.click({ force: true });
  await keep.click();

  expect(callsNow()).toEqual([0, 1]);
});

test("the message stands 16 pixels under the buttons, in the element the page gets", async () => {
  const messageRef = createRef<HTMLDivElement>();
  await renderQuestion({ messageRef, message: { problem: { text: blockedText, alertKey: 1 } } });
  const alert = group.getByRole("alert");
  await expect.element(alert).toBeVisible();

  const gap = alert.element().getBoundingClientRect().top - confirm.element().getBoundingClientRect().bottom;

  expect(Math.round(gap)).toBe(16);
  expect(messageRef.current?.contains(alert.element())).toBe(true);
});

test("a long text wraps inside 560 pixels and inside a narrow page", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 800);
  const text = "W".repeat(200);
  await renderQuestion({ question: text });
  const asked = page.getByRole("group", { name: text, exact: true }).element();
  const sizesNow = () => [asked.getBoundingClientRect().width, asked.scrollWidth - asked.clientWidth];

  expect(sizesNow()).toEqual([560, 0]);
  await page.viewport(320, 800);

  await expect.poll(() => sizesNow()[0]).toBeLessThanOrEqual(320);
  expect(sizesNow()[1]).toBe(0);
});
