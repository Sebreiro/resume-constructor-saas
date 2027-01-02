import { expect, test } from "vitest";
import { withKnownParts } from "./known-parts";

const [flour, salt] = [
  { id: "flour", grams: 500 },
  { id: "salt", grams: 10 },
];

/**
 * An answer no feature reads: a recipe with its author, its ingredients and the notes, which have no ids.
 */
const bread = {
  title: "Bread",
  author: { name: "Example Baker" },
  ingredients: [flour, salt],
  notes: ["Knead", "Rest"],
};

test("an answer that says the same is the one before it", () => {
  const again = structuredClone(bread);

  expect(again).not.toBe(bread);
  expect(withKnownParts(bread, again)).toBe(bread);
});

test("a changed part is a new object among the known ones, also when it stands in another place", () => {
  const now = { ...bread, ingredients: [{ id: "salt", grams: 12 }, flour] };

  const known = withKnownParts(bread, structuredClone(now));

  expect(known).toEqual(now);
  expect(known).not.toBe(bread);
  expect(known.author).toBe(bread.author);
  expect(known.notes).toBe(bread.notes);
  expect(known.ingredients[0]).not.toBe(salt);
  expect(known.ingredients[1]).toBe(flour);
});

test("a part without an id is known by its kind in another place, and a kind that comes twice by its place", () => {
  const [dough, step, otherStep] = [
    { kind: "dough", rests: [flour] },
    { kind: "step", text: "Knead" },
    { kind: "step", text: "Bake" },
  ];
  const before = { parts: [dough, step, otherStep] };

  const moved = withKnownParts(before, structuredClone({ parts: [step, dough, otherStep] }));

  expect(moved.parts.map((part) => [step, dough, otherStep].findIndex((known) => known === part))).toEqual([-1, 1, 2]);
  expect(withKnownParts(before, structuredClone(before))).toBe(before);
});
