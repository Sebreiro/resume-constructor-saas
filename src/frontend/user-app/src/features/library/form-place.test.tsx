import { StrictMode, useState } from "react";
import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { mockFilledLibrary } from "@/api";
import type { LibraryResponseDto } from "@/api";
import { renderScreen } from "@/shared/testing";
import { FormPlace, PlacedForm } from "./form-place";
import { useLibraryPage } from "./use-library-page";

const library: LibraryResponseDto = mockFilledLibrary;

const nothing = (): void => undefined;

/**
 * A form that another part of the page takes over at a press of F2, as an item does when it was just made, and at the
 * first key in the field "Name", whose text the page holds as the forms of the library do.
 */
const TestPage = () => {
  const libraryPage = useLibraryPage(library, { announce: nothing, onSavedNotRead: nothing });
  const [isTaken, setIsTaken] = useState(false);
  const [name, setName] = useState("one name");

  return (
    <>
      <ul>
        {isTaken ? (
          <li>
            <FormPlace page={libraryPage} />
          </li>
        ) : null}
      </ul>
      {isTaken ? null : (
        <section>
          <FormPlace page={libraryPage} />
        </section>
      )}
      <PlacedForm page={libraryPage}>
        <form
          onKeyDown={({ key }) => {
            setIsTaken((was) => was || key === "F2");
          }}
        >
          <input
            aria-label="Name"
            value={name}
            onChange={({ target }) => {
              setName(target.value);
              setIsTaken(true);
            }}
          />
          <input aria-label="Line" defaultValue="one line" />
          <input aria-label="Address" type="email" defaultValue="ada@example.test" />
          <div role="textbox" aria-label="Area" contentEditable suppressContentEditableWarning>
            one area
          </div>
        </form>
      </PlacedForm>
    </>
  );
};

/**
 * The page as the app draws it. In development React takes each new part off the page once and puts it back.
 */
const strictPage = (
  <StrictMode>
    <TestPage />
  </StrictMode>
);

/**
 * Takes the move that keeps an element in the page from the browser until the test ends, as in a browser without it.
 */
const withoutMove = (): void => {
  const move = Object.getOwnPropertyDescriptor(Element.prototype, "moveBefore");
  if (move !== undefined) {
    Reflect.deleteProperty(Element.prototype, "moveBefore");
    onTestFinished(() => {
      Object.defineProperty(Element.prototype, "moveBefore", move);
    });
  }
};

test.for(
  ["Line", "Address", "Area"].flatMap((name) => [
    { name, browser: "as it is", prepare: nothing },
    { name, browser: "without moveBefore", prepare: withoutMove },
  ]),
)(
  "a form that gets another place keeps its element, its focus and its cursor: $name, $browser",
  async ({ name, prepare }) => {
    prepare();
    await renderScreen(strictPage, { path: "/library" });
    const field = page.getByRole("textbox", { name, exact: true });
    const element = field.element();
    const textNow = (): string | null => (element instanceof HTMLInputElement ? element.value : element.textContent);
    const before = textNow() ?? "";
    await expect.element(page.getByRole("listitem")).not.toBeInTheDocument();
    await field.click();
    await userEvent.keyboard("{End}{ArrowLeft}{ArrowLeft}");

    await userEvent.keyboard("{F2}x");

    await expect.element(page.getByRole("listitem").getByRole("textbox", { name, exact: true })).toHaveFocus();
    expect(field.element()).toBe(element);
    expect(textNow()).toBe(`${before.slice(0, -2)}x${before.slice(-2)}`);
  },
);

test.for([
  { browser: "as it is", prepare: nothing },
  { browser: "without moveBefore", prepare: withoutMove },
])("a key whose own step gives the form another place leaves the cursor after it: $browser", async ({ prepare }) => {
  prepare();
  await renderScreen(strictPage, { path: "/library" });
  const field = page.getByRole("textbox", { name: "Name", exact: true });
  await field.click();
  await userEvent.keyboard("{End}{ArrowLeft}{ArrowLeft}");

  await userEvent.keyboard("xy");

  await expect.element(page.getByRole("listitem")).toBeInTheDocument();
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveValue("one naxyme");
});

test("the element of a form leaves the document with the form", async () => {
  const { screen } = await renderScreen(strictPage, { path: "/library" });
  await expect.element(page.getByRole("textbox", { name: "Line", exact: true })).toBeVisible();
  const host = page.getByRole("textbox", { name: "Line", exact: true }).element().closest("form")?.parentElement;
  expect(host?.isConnected).toBe(true);

  await screen.unmount();

  expect(host?.isConnected).toBe(false);
});
