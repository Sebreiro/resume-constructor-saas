import { expect, test } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { TextLink, textLinkClassName } from "./text-link";
import type { TextLinkProps } from "./text-link";

const linkText = "Terms of Service";
const linkTarget = "#terms-of-service";

const blue = "rgb(11, 98, 196)";
const blueHover = "rgb(9, 84, 168)";

/**
 * Renders a text link to the document with the given props and finds it.
 *
 * @param props - The props of the link, beside its target and its text.
 * @returns The locator of the link.
 */
const renderLink = async (props: TextLinkProps) => {
  const screen = await render(
    <TextLink href={linkTarget} {...props}>
      {linkText}
    </TextLink>,
  );
  return screen.getByRole("link", { name: linkText });
};

test("a text link opens in the same tab by default", async () => {
  const link = await renderLink({ className: "extra", title: "Opens here" });

  await expect.element(link).toHaveAttribute("href", linkTarget);
  await expect.element(link).toHaveAttribute("title", "Opens here");
  await expect.element(link).toHaveClass("extra");
  await expect.element(link).not.toHaveAttribute("target");
  await expect.element(link).not.toHaveAttribute("rel");
});

test("newTab sets target and rel", async () => {
  const link = await renderLink({ newTab: true, rel: "author", target: "_self" });

  await expect.element(link).toHaveAttribute("target", "_blank");
  await expect.element(link).toHaveAttribute("rel", "noopener noreferrer");
});

test("textLinkClassName gives the class of the size", async () => {
  const screen = await render(
    <>
      <a href={linkTarget} className={textLinkClassName("small")}>
        Small
      </a>
      <a href={linkTarget} className={textLinkClassName("body")}>
        Body
      </a>
      <TextLink href={linkTarget}>Default</TextLink>
      <TextLink href={linkTarget} size="small">
        Footer
      </TextLink>
    </>,
  );
  const small = screen.getByRole("link", { name: "Small" });
  const body = screen.getByRole("link", { name: "Body" });

  await expect.element(small).toBeVisible();
  expect(textLinkClassName("small")).not.toBe(textLinkClassName("body"));
  expect(textLinkClassName()).toBe(textLinkClassName("body"));
  expect(getComputedStyle(small.element()).fontSize).toBe("13px");
  expect(getComputedStyle(body.element()).fontSize).toBe("15px");
  await expect.element(screen.getByRole("link", { name: "Default" })).toHaveClass(textLinkClassName("body"));
  await expect.element(screen.getByRole("link", { name: "Footer" })).toHaveClass(textLinkClassName("small"));
});

test("a text link is blue and underlined, and takes the hover color under the pointer", async () => {
  const screen = await render(
    <>
      <TextLink href={linkTarget}>{linkText}</TextLink>
      <a href={linkTarget} className={textLinkClassName("small")}>
        Router link
      </a>
    </>,
  );

  for (const name of [linkText, "Router link"]) {
    const link = screen.getByRole("link", { name });
    await expect.element(link).toBeVisible();
    const style = getComputedStyle(link.element());

    expect([style.color, style.textDecorationLine]).toEqual([blue, "underline"]);
    await userEvent.hover(link);
    await expect.poll(() => getComputedStyle(link.element()).color).toBe(blueHover);
    await userEvent.unhover(link);
  }
});
