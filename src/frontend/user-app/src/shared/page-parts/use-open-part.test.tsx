import { useImperativeHandle, useRef, useState } from "react";
import { beforeEach, expect, test, vi } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { useOpenPart } from "./use-open-part";
import type { OpenPart, OpenPartState } from "./use-open-part";

/**
 * A place of a page no feature has: a shelf of a pantry, by the room it is in and its number there.
 */
interface ShelfPlace {
  readonly room: "kitchen" | "cellar";
  readonly shelf: number;
}

type PantryPart = OpenPart<ShelfPlace>;

const addInKitchen: PantryPart = { spot: "add", room: "kitchen", shelf: 1 };

const editInCellar: PantryPart = { spot: "edit", room: "cellar", shelf: 2 };

const deleteInCellar: PantryPart = { spot: "delete", room: "cellar", shelf: 2 };

const nameOf = ({ spot, room, shelf }: PantryPart): string => `${spot} ${room} ${String(shelf)}`;

const button = (name: string) => page.getByRole("button", { name, exact: true });

const buttonOf = (part: PantryPart) => button(nameOf(part));

/**
 * The open part: a field that is changed when it holds a text, the button that takes focus, and how often the form said
 * that its text is not saved.
 */
const ShelfForm = ({ openPart, part }: { readonly openPart: OpenPartState<ShelfPlace>; readonly part: PantryPart }) => {
  const [text, setText] = useState("");
  const [timesSaid, setTimesSaid] = useState(0);
  const formRef = useRef<HTMLFormElement>(null);
  const keepRef = useRef<HTMLButtonElement>(null);

  useImperativeHandle(openPart.formRef, () => ({
    isChanged: () => text !== "",
    sayFinishFirst: () => {
      setTimesSaid((times) => times + 1);
    },
    focusTarget: () => keepRef.current,
    element: () => formRef.current,
  }));

  return (
    <form ref={formRef} aria-label={nameOf(part)}>
      <input
        aria-label="Label"
        value={text}
        onChange={({ target }) => {
          setText(target.value);
        }}
      />
      <button ref={keepRef} type="button">
        Keep
      </button>
      <p>{`Said ${String(timesSaid)} times`}</p>
    </form>
  );
};

const onCount = vi.fn<() => void>();

const Pantry = () => {
  const openPart = useOpenPart<ShelfPlace>();
  const { part, openings, isWaiting, press } = openPart;
  const opens = [addInKitchen, editInCellar, deleteInCellar].map((place) => ({
    name: nameOf(place),
    onPress: () => {
      press(() => {
        openPart.open(place);
      });
    },
  }));
  const count = {
    name: "Count",
    onPress: () => {
      press(onCount);
    },
  };
  const request = {
    name: isWaiting ? "End the request" : "Start a request",
    onPress: () => {
      openPart.setIsWaiting(!isWaiting);
    },
  };

  return (
    <>
      {[...opens, count, request].map(({ name, onPress }) => (
        <button key={name} type="button" onClick={onPress}>
          {name}
        </button>
      ))}
      {part && <ShelfForm key={openings} openPart={openPart} part={part} />}
    </>
  );
};

const openForms = (): (string | null)[] =>
  page
    .getByRole("form")
    .elements()
    .map((form) => form.getAttribute("aria-label"));

const label = page.getByLabelText("Label", { exact: true });

/**
 * Presses "Count" and expects that it closes what is open and does its own work once.
 */
const expectCountCloses = async (): Promise<void> => {
  await button("Count").click();

  await expect.poll(openForms).toEqual([]);
  expect(onCount).toHaveBeenCalledOnce();
};

beforeEach(() => {
  onCount.mockClear();
});

test("one part is open at a time, and a press elsewhere closes it", async () => {
  await render(<Pantry />);
  expect(openForms()).toEqual([]);

  for (const part of [addInKitchen, editInCellar, deleteInCellar]) {
    await buttonOf(part).click();
    await expect.poll(openForms).toEqual([nameOf(part)]);
  }

  await expectCountCloses();
});

test("a changed form is held and says so for each press elsewhere, until its text is as before", async () => {
  await render(<Pantry />);
  await buttonOf(editInCellar).click();
  await label.fill("Jam");

  for (const [index, other] of [buttonOf(addInKitchen), button("Count")].entries()) {
    await label.click();
    await other.click();
    await expect.element(page.getByText(`Said ${String(index + 1)} times`, { exact: true })).toBeVisible();
    await expect.element(button("Keep")).toHaveFocus();
  }
  expect(openForms()).toEqual([nameOf(editInCellar)]);
  await expect.element(label).toHaveValue("Jam");
  expect(onCount).not.toHaveBeenCalled();

  await label.fill("");
  await buttonOf(addInKitchen).click();
  await expect.poll(openForms).toEqual([nameOf(addInKitchen)]);
});

test("a press elsewhere does nothing while a request runs", async () => {
  await render(<Pantry />);
  await buttonOf(editInCellar).click();
  await button("Start a request").click();
  await expect.element(button("End the request")).toBeVisible();

  await button("Count").click();
  expect(openForms()).toEqual([nameOf(editInCellar)]);
  expect(onCount).not.toHaveBeenCalled();

  await button("End the request").click();
  await expectCountCloses();
});
