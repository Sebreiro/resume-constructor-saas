import { Link } from "@tanstack/react-router";
import { useImperativeHandle, useRef, useState } from "react";
import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { sessionQueryOptions } from "@/api";
import { renderScreen } from "@/shared/testing";
import { useLeavingGuard } from "./use-leaving-guard";
import { useOpenPart } from "./use-open-part";

/**
 * A garden plan, which no feature has. A place of it is a bed by its row, and the note of one bed is open.
 */
const GardenPlan = () => {
  const openPart = useOpenPart<{ readonly row: number }>();
  const [note, setNote] = useState("");
  const noteRef = useRef<HTMLInputElement>(null);
  useLeavingGuard(openPart);

  useImperativeHandle(openPart.formRef, () => ({
    isChanged: () => openPart.part?.row === 3 && note !== "",
    sayFinishFirst: () => undefined,
    focusTarget: () => noteRef.current,
    element: () => null,
  }));

  return (
    <>
      <Link to="/terms">Terms</Link>
      <button
        type="button"
        onClick={() => {
          openPart.open({ spot: "edit", row: 3 });
        }}
      >
        Open the third row
      </button>
      <input
        ref={noteRef}
        aria-label="Note"
        value={note}
        onChange={(event) => {
          setNote(event.target.value);
        }}
      />
    </>
  );
};

const note = page.getByLabelText("Note", { exact: true });

const terms = page.getByRole("link", { name: "Terms", exact: true });

/**
 * Renders the plan for a signed-in user, opens the third row and types a note.
 *
 * @param typed - The note; an empty one leaves the open part unchanged.
 * @returns The reader of the path the app is at.
 */
const openRow = async (typed: string) => {
  const { router, queryClient } = await renderScreen(<GardenPlan />, { path: "/account" });
  queryClient.setQueryData(sessionQueryOptions().queryKey, { state: "SignedIn", email: "ada@example.test" });
  await page.getByRole("button", { name: "Open the third row", exact: true }).click();
  await note.fill(typed);

  return () => router.state.location.pathname;
};

test("holds a changed part at a place of any page, and focus goes to it", async () => {
  const pathNow = await openRow("Beans");

  await terms.click();

  await expect.element(note).toHaveFocus();
  await expect.element(note).toHaveValue("Beans");
  expect(pathNow()).toBe("/account");
});

test("lets an unchanged part go", async () => {
  const pathNow = await openRow("");

  await terms.click();

  await expect.poll(pathNow).toBe("/terms");
  await expect.element(note).not.toBeInTheDocument();
});
