import { useState } from "react";

type Members = Readonly<Record<string, unknown>>;

const isObject = (value: unknown): value is object => typeof value === "object" && value !== null;

const isPlain = (value: unknown): value is Members => isObject(value) && !Array.isArray(value);

/**
 * Names a part of a list, so it is found again in another place: by its id, else by its kind, as a section that every
 * library has carries one, and by its place when it has neither.
 */
const keyOf = (part: unknown, index: number): unknown =>
  (isPlain(part) ? (part["id"] ?? part["kind"]) : undefined) ?? index;

const knownList = (before: readonly unknown[], now: readonly unknown[]): readonly unknown[] => {
  const known = new Map(before.map((part, index) => [keyOf(part, index), part]));
  const parts = now.map((part, index) => {
    const key = keyOf(part, index);
    const inPlace = before[index];
    return knownValue(keyOf(inPlace, index) === key ? inPlace : known.get(key), part);
  });
  return parts.length === before.length && parts.every((part, index) => part === before[index]) ? before : parts;
};

const knownMembers = (before: Members, now: Members): Members => {
  const members = Object.entries(now).map(([name, part]) => [name, knownValue(before[name], part)] as const);
  const isSame = ([name, part]: readonly [string, unknown]): boolean => name in before && part === before[name];
  return members.length === Object.keys(before).length && members.every(isSame) ? before : Object.fromEntries(members);
};

const knownValue = (before: unknown, now: unknown): unknown => {
  if (Array.isArray(before) && Array.isArray(now)) {
    return knownList(before, now);
  }
  return isPlain(before) && isPlain(now) ? knownMembers(before, now) : now;
};

/**
 * Puts the objects of an older answer in the place of those of a newer one that say the same, in every depth. So what
 * was drawn from a part that did not change can tell it by the object. An item of a list is known by its id, or by its
 * kind when it has no id, also in another place of the list. When several have one key, the one in the same place is
 * taken first.
 *
 * @typeParam Answer - An answer of the server, as JSON holds it.
 * @param before - The older answer.
 * @param now - The newer answer.
 * @returns What the newer answer says: the older answer itself when it says the same.
 */
export const withKnownParts = <Answer>(before: Answer, now: Answer): Answer => knownValue(before, now) as Answer;

/**
 * Gives each answer with the parts that are known from the one before it: see {@link withKnownParts}. It is for a query
 * that shares no parts itself, because its page tells by a new object that the answer was read.
 *
 * @typeParam Answer - An answer of the server.
 * @param answer - The answer that was read last, which is another object after each read.
 * @returns What it says. It stays the same object as long as no answer says something else.
 */
export const useKnownParts = <Answer>(answer: Answer): Answer => {
  const [last, setLast] = useState({ answer, known: answer });

  if (last.answer === answer) {
    return last.known;
  }
  const known = withKnownParts(last.known, answer);
  setLast({ answer, known });
  return known;
};
