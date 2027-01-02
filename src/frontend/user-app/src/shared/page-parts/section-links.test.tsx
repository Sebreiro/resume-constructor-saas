import { useState } from "react";
import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { renderScreen } from "@/shared/testing";
import { SectionLinks } from "./section-links";
import type { PageSection } from "./section-links";

const soups: PageSection = { id: "soups", heading: "Soups" };

const breads: PageSection = { id: "breads", heading: "Breads" };

/**
 * A section the user made, with a title that looks like markup.
 */
const pies: PageSection = { id: "section-7", heading: "Pies <b>of</b> my aunt" };

/**
 * A recipe book, which no feature has: the user takes the soups out of it and puts the pies in.
 */
const RecipeBook = () => {
  const [sections, setSections] = useState([soups, breads]);

  return (
    <>
      <SectionLinks sections={sections} label="Parts of the book" route={{ to: "/account" }} />
      <button
        type="button"
        onClick={() => {
          setSections([breads, pies]);
        }}
      >
        Change the book
      </button>
      {sections.map(({ id, heading }) => (
        <section key={id} id={id} aria-labelledby={`${id}-heading`} style={{ height: 1500 }}>
          <h2 id={`${id}-heading`} tabIndex={-1}>
            {heading}
          </h2>
        </section>
      ))}
    </>
  );
};

const links = page.getByRole("navigation", { name: "Parts of the book", exact: true });

const linksNow = () =>
  links
    .getByRole("link")
    .elements()
    .map((link) => [link.textContent, link.getAttribute("href")]);

const topOf = (id: string): number => Math.abs(document.getElementById(id)?.getBoundingClientRect().top ?? NaN);

test("is a navigation with the name of its page and one link for each section", async () => {
  await renderScreen(<RecipeBook />, { path: "/account" });

  await expect.element(links.getByRole("list")).toBeVisible();
  expect(linksNow()).toEqual([
    ["Soups", "/account#soups"],
    ["Breads", "/account#breads"],
  ]);
});

test("follows a list that the user changes, and a press on a new link goes to its section", async () => {
  const { router } = await renderScreen(<RecipeBook />, { path: "/account" });
  await page.getByRole("button", { name: "Change the book", exact: true }).click();
  await expect.poll(linksNow).toEqual([
    ["Breads", "/account#breads"],
    [pies.heading, "/account#section-7"],
  ]);

  await links.getByRole("link", { name: pies.heading, exact: true }).click();

  const heading = page.getByRole("heading", { name: pies.heading, exact: true });
  await expect.element(heading).toHaveFocus();
  await expect.poll(() => topOf("section-7")).toBeLessThan(1);
  expect(router.state.location.hash).toBe("section-7");
});
