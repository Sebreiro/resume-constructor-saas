import { expect, onTestFinished, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { I18nProvider, setLanguage, useTranslation } from "@/shared/i18n";
import type { FieldError } from "./field-error";
import { useErrorLines } from "./use-error-lines";

/**
 * The fields of a form no feature has, in its order: a select with the course of a dish, and an editing area with
 * the notes of the cook.
 */
const dishFields = ["course", "notes"] as const;

type DishField = (typeof dishFields)[number];

const dishTexts = {
  en: { course: "Choose a course.", notes: "Write the notes.", tooLong: "The notes are too long. Most:" },
  es: { course: "Elige un plato.", notes: "Escribe las notas.", tooLong: "Las notas son muy largas. Máximo:" },
} as const;

const required: FieldError = { code: "Required" };

/**
 * Puts a field on the page for one test.
 *
 * @param element - The element of the field.
 * @returns The element.
 */
const onPage = <Element extends HTMLElement>(element: Element): Element => {
  document.body.append(element);
  onTestFinished(() => {
    element.remove();
  });
  return element;
};

const editingArea = (): HTMLElement => {
  const area = document.createElement("div");
  area.contentEditable = "true";
  return area;
};

/**
 * Runs the hook for the dish form, with a real select and a real editing area on the page.
 *
 * @returns The two fields, and the holder of what the hook gives at the last render.
 */
const renderLines = async () => {
  const course = onPage(document.createElement("select"));
  const notes = onPage(editingArea());
  const inputs = { course: { current: course }, notes: { current: notes } };
  const { result } = await renderHook(
    () => {
      const texts = dishTexts[useTranslation().language];
      return useErrorLines(dishFields, inputs, (field: DishField, { code, limit }) =>
        code === "TooLong" ? `${texts.tooLong} ${String(limit)}` : texts[field],
      );
    },
    { wrapper: I18nProvider },
  );

  return { course, notes, lines: result };
};

test("moves focus to a select that is the first field with an error", async () => {
  const { course, lines } = await renderLines();

  const hasError = lines.current.show({ notes: required, course: required });

  expect(hasError).toBe(true);
  expect(document.activeElement).toBe(course);
  await expect.poll(() => lines.current.lineOf("course").error).toBe(dishTexts.en.course);
  expect(lines.current.lineOf("notes").error).toBe(dishTexts.en.notes);
});

test("moves focus to an editing area that is the first field with an error", async () => {
  const { notes, lines } = await renderLines();

  const hasError = lines.current.show({ course: undefined, notes: required });

  expect(hasError).toBe(true);
  expect(document.activeElement).toBe(notes);
  await expect.poll(() => lines.current.lineOf("notes").error).toBe(dishTexts.en.notes);
  expect(lines.current.lineOf("course")).toEqual({});
});

test("makes the line an alert only when its field already has focus", async () => {
  const { notes, lines } = await renderLines();

  lines.current.show({ notes: required });
  await expect.poll(() => lines.current.lineOf("notes").error).toBe(dishTexts.en.notes);
  expect(lines.current.lineOf("notes").errorAlertKey).toBeUndefined();

  lines.current.show({ notes: required });
  await expect.poll(() => lines.current.lineOf("notes").errorAlertKey).toBe(2);
  expect(document.activeElement).toBe(notes);

  lines.current.show({ course: required, notes: required });
  await expect.poll(() => lines.current.lineOf("course").error).toBe(dishTexts.en.course);
  expect(dishFields.map((field) => lines.current.lineOf(field).errorAlertKey)).toEqual([undefined, undefined]);
});

test("hides a line when its field changes", async () => {
  const { lines } = await renderLines();
  lines.current.show({ course: required, notes: required });
  await expect.poll(() => lines.current.lineOf("course").error).toBe(dishTexts.en.course);

  lines.current.hide("course");

  await expect.poll(() => lines.current.lineOf("course")).toEqual({});
  expect(lines.current.lineOf("notes").error).toBe(dishTexts.en.notes);
});

test("puts a field error of the server on its field", async () => {
  const { notes, lines } = await renderLines();

  lines.current.showRefused({ kind: "fieldErrors", errors: { notes: { code: "TooLong", limit: 900 } } });

  await expect.poll(() => lines.current.lineOf("notes").error).toBe(`${dishTexts.en.tooLong} 900`);
  expect(document.activeElement).toBe(notes);
  expect(lines.current.lineOf("course")).toEqual({});

  lines.current.showRefused({ kind: "failed" });
  await setLanguage("es");

  await expect.poll(() => lines.current.lineOf("notes").error).toBe(`${dishTexts.es.tooLong} 900`);
});

/**
 * Puts the editing area of the notes far down on the page, 90 px under the start of its label.
 *
 * @param notes - The editing area.
 * @param height - The height of the area in px.
 * @returns The label.
 */
const placeFarDown = (notes: HTMLElement, height: number): HTMLElement => {
  const label = document.createElement("p");
  label.id = "notes-label";
  label.textContent = "Notes";
  label.style.cssText = "height: 90px; margin: 2000px 0 0";
  notes.before(onPage(label));
  notes.setAttribute("aria-labelledby", label.id);
  notes.style.cssText = `height: ${String(height)}px; margin-bottom: 2000px`;
  onTestFinished(() => {
    window.scrollTo(0, 0);
  });
  return label;
};

/**
 * Sees that a step leaves a scrolled page where it is.
 */
const expectNoScroll = (step: () => void): void => {
  const scrolled = window.scrollY;
  expect(scrolled).toBeGreaterThan(0);

  step();

  expect(window.scrollY).toBe(scrolled);
};

test("puts a cut field in the middle of the window with its label, and then leaves the page as it is", async () => {
  const { notes, lines } = await renderLines();
  const label = placeFarDown(notes, 100);
  const spaces = () => [label.getBoundingClientRect().top, window.innerHeight - notes.getBoundingClientRect().bottom];
  notes.scrollIntoView({ block: "start", behavior: "instant" });
  expect(spaces()[0]).toBeCloseTo(-90, 0);

  lines.current.show({ notes: required });

  const [above = NaN, below = NaN] = spaces();
  expect(above).toBeGreaterThan(0);
  expect(Math.abs(above - below)).toBeLessThanOrEqual(1.5);

  window.scrollBy({ top: above, behavior: "instant" });
  expectNoScroll(() => lines.current.show({ notes: required }));
});

test("leaves a field that is higher than the window where the user reads it", async () => {
  const { notes, lines } = await renderLines();
  placeFarDown(notes, 2 * window.innerHeight);
  notes.focus();
  notes.scrollIntoView({ block: "end", behavior: "instant" });

  expectNoScroll(() => lines.current.show({ notes: required }));
});
