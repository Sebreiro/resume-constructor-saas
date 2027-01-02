import { expect, onTestFinished, test } from "vitest";
import { server, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { Button } from "./button";
import type { ButtonVariant } from "./button";
import { showContrastTheme } from "@/shared/testing";
import { PrimaryButton } from "./primary-button";

/**
 * Reads the computed background color of the element a locator finds.
 *
 * @param element - The rendered element.
 * @returns The CSS `background-color` value, for example `rgb(11, 98, 196)`.
 */
const backgroundOf = (element: Element): string => getComputedStyle(element).backgroundColor;

/**
 * Computes the relative luminance of a color, as WCAG 2 defines it.
 *
 * @param color - A computed CSS color with no transparency, for example `rgb(11, 98, 196)`.
 * @returns The luminance, from 0 to 1.
 */
const luminanceOf = (color: string): number => {
  const [red = 0, green = 0, blue = 0] = (color.match(/\d+/gu) ?? []).map((channel) => {
    const share = Number(channel) / 255;
    return share <= 0.04045 ? share / 12.92 : ((share + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
};

/**
 * Computes the contrast of the label of a button with its background.
 *
 * @param button - The rendered button.
 * @returns The contrast ratio, from 1 to 21.
 */
const labelContrastOf = (button: Element): number => {
  const luminances = [luminanceOf(getComputedStyle(button).color), luminanceOf(backgroundOf(button))];
  return (Math.max(...luminances) + 0.05) / (Math.min(...luminances) + 0.05);
};

test("Button passes native attributes through", async () => {
  const screen = await render(
    <Button type="submit" disabled title="Save the resume" aria-describedby="hint" className="extra" data-kind="save">
      Save
    </Button>,
  );
  const button = screen.getByRole("button", { name: "Save" });

  await expect.element(button).toHaveAttribute("type", "submit");
  await expect.element(button).toBeDisabled();
  await expect.element(button).toHaveAttribute("title", "Save the resume");
  await expect.element(button).toHaveAttribute("aria-describedby", "hint");
  await expect.element(button).toHaveAttribute("data-kind", "save");
  await expect.element(button).toHaveClass("extra");
});

test("Button is of type button when no type is passed", async () => {
  const screen = await render(<Button>Close</Button>);

  await expect.element(screen.getByRole("button", { name: "Close" })).toHaveAttribute("type", "button");
});

test("PrimaryButton renders Button with its fixed props", async () => {
  const screen = await render(
    <>
      <PrimaryButton size="compact">Primary</PrimaryButton>
      <Button variant="filled" size="compact">
        Base
      </Button>
    </>,
  );
  const primary = screen.getByRole("button", { name: "Primary" }).element();
  const base = screen.getByRole("button", { name: "Base" }).element();

  expect(primary.getAttribute("class")).toBe(base.getAttribute("class"));
  expect(primary.getAttribute("type")).toBe("button");
});

test("PrimaryButton has the filled look from the global stylesheet", async () => {
  const screen = await render(<PrimaryButton>Look up</PrimaryButton>);
  const primary = screen.getByRole("button", { name: "Look up" }).element();

  expect(backgroundOf(primary)).toBe("rgb(11, 98, 196)");
  expect(getComputedStyle(primary).color).toBe("rgb(255, 255, 255)");
});

test("Button keeps the look of its own variant", async () => {
  const screen = await render(
    <>
      <Button variant="tonal">Tonal</Button>
      <Button variant="outlined">Outlined</Button>
    </>,
  );

  expect(backgroundOf(screen.getByRole("button", { name: "Tonal" }).element())).toBe("rgb(211, 221, 236)");
  expect(backgroundOf(screen.getByRole("button", { name: "Outlined" }).element())).toBe("rgb(255, 255, 255)");
});

test("the danger variant is red, with the text color for red, and a darker red under the pointer", async () => {
  const screen = await render(<Button variant="danger">Delete the job</Button>);
  const button = screen.getByRole("button", { name: "Delete the job" });
  await expect.element(button).toBeVisible();
  const style = getComputedStyle(button.element());

  expect([style.backgroundColor, style.color]).toEqual(["rgb(192, 48, 61)", "rgb(255, 255, 255)"]);
  expect([style.height, style.fontSize, style.fontWeight]).toEqual(["40px", "15px", "700"]);

  await userEvent.hover(button);

  await expect.poll(() => backgroundOf(button.element())).toBe("rgb(168, 40, 52)");
});

test("a danger button that waits has the unavailable look and no red", async () => {
  const screen = await render(
    <Button variant="danger" aria-disabled="true">
      Delete the role
    </Button>,
  );
  const button = screen.getByRole("button", { name: "Delete the role" });
  const lookOf = () => [backgroundOf(button.element()), getComputedStyle(button.element()).color];

  await expect.element(button).toBeVisible();
  expect(lookOf()).toEqual(["rgb(234, 237, 241)", "rgb(85, 93, 104)"]);

  await userEvent.hover(button);

  expect(lookOf()).toEqual(["rgb(234, 237, 241)", "rgb(85, 93, 104)"]);
});

test("an outlined compact button is 36 px high with 13 px text on the surface color", async () => {
  const screen = await render(
    <Button variant="outlined" size="compact">
      Move up
    </Button>,
  );
  const style = getComputedStyle(screen.getByRole("button", { name: "Move up" }).element());

  expect([style.height, style.fontSize, style.paddingLeft, style.paddingRight]).toEqual(["36px", "13px", "8px", "8px"]);
  expect(style.backgroundColor).toBe("rgb(255, 255, 255)");
});

test("the label of a button stays on one line, in every variant", async () => {
  const screen = await render(
    <>
      <Button>Filled label</Button>
      <Button variant="tonal">Tonal label</Button>
      <Button variant="outlined">Outlined label</Button>
      <Button variant="danger">Danger label</Button>
      <PrimaryButton>Primary label</PrimaryButton>
    </>,
  );

  for (const name of ["Filled label", "Tonal label", "Outlined label", "Danger label", "Primary label"]) {
    expect(getComputedStyle(screen.getByRole("button", { name }).element()).whiteSpace).toBe("nowrap");
  }
});

test("a button reached with the keyboard shows the global focus ring: 2 px --blue with a 2 px offset", async () => {
  const screen = await render(
    <>
      <PrimaryButton>Try again</PrimaryButton>
      <Button variant="outlined">Cancel</Button>
    </>,
  );

  for (const name of ["Try again", "Cancel"]) {
    await userEvent.tab();
    const button = screen.getByRole("button", { name });
    await expect.element(button).toHaveFocus();
    const style = getComputedStyle(button.element());

    expect(button.element().matches(":focus-visible")).toBe(true);
    expect([style.outlineStyle, style.outlineWidth, style.outlineColor, style.outlineOffset]).toEqual([
      "solid",
      "2px",
      "rgb(11, 98, 196)",
      "2px",
    ]);
  }
});

test.for(["start", "end"] as const)(
  "a button at the edge of the window shows its whole focus ring: %s",
  async (edge) => {
    const screen = await render(
      <div role="group" tabIndex={-1} style={{ padding: "2000px 0" }}>
        <Button>Edit</Button>
      </div>,
    );
    const button = screen.getByRole("button", { name: "Edit" }).element();
    const ring = 4;
    const roomNow = (): number => {
      const { top, bottom } = button.getBoundingClientRect();
      return Math.round(edge === "start" ? top : window.innerHeight - bottom);
    };
    onTestFinished(() => {
      window.scrollTo(0, 0);
    });
    screen.getByRole("group").element().focus({ preventScroll: true });
    button.scrollIntoView({ block: edge, behavior: "instant" });
    window.scrollBy({ top: edge === "start" ? roomNow() : -roomNow(), behavior: "instant" });
    expect(roomNow()).toBe(0);

    await userEvent.tab();

    expect(document.activeElement).toBe(button);
    await expect.poll(roomNow).toBeGreaterThanOrEqual(ring);
  },
);

test("a button with aria-disabled has the disabled look: a pale button with a readable, muted label", async () => {
  const variants: ButtonVariant[] = ["filled", "tonal", "outlined", "danger"];
  const screen = await render(
    <>
      {variants.map((variant) => (
        <Button key={variant} variant={variant} aria-disabled="true">
          {`Waiting ${variant}`}
        </Button>
      ))}
      {variants.map((variant) => (
        <Button key={variant} variant={variant} disabled>
          {`Disabled ${variant}`}
        </Button>
      ))}
    </>,
  );

  for (const variant of variants) {
    const waiting = screen.getByRole("button", { name: `Waiting ${variant}` });
    const disabled = screen.getByRole("button", { name: `Disabled ${variant}` }).element();

    await expect.element(waiting).toBeVisible();
    expect(getComputedStyle(waiting.element()).cursor).toBe("not-allowed");
    expect(backgroundOf(waiting.element())).toBe("rgb(234, 237, 241)");
    expect(backgroundOf(waiting.element())).toBe(backgroundOf(disabled));
    expect(getComputedStyle(waiting.element()).color).toBe("rgb(85, 93, 104)");
    expect(getComputedStyle(waiting.element()).color).toBe(getComputedStyle(disabled).color);
    expect(labelContrastOf(waiting.element())).toBeGreaterThanOrEqual(4.5);
    await userEvent.hover(waiting);
    expect(backgroundOf(waiting.element())).toBe("rgb(234, 237, 241)");
    expect(getComputedStyle(waiting.element()).color).toBe("rgb(85, 93, 104)");
  }
});

test("a button that waits does not look like the same button at rest, in every variant", async () => {
  const variants: ButtonVariant[] = ["filled", "tonal", "outlined", "danger"];
  const screen = await render(
    <>
      {variants.map((variant) => (
        <Button key={variant} variant={variant}>{`Ready ${variant}`}</Button>
      ))}
      {variants.map((variant) => (
        <Button key={variant} variant={variant} aria-disabled="true">
          {`Waiting ${variant}`}
        </Button>
      ))}
    </>,
  );
  const lookOf = (name: string) => {
    const button = screen.getByRole("button", { name }).element();
    return { button, edge: getComputedStyle(button).borderTopColor, lightness: luminanceOf(backgroundOf(button)) };
  };

  for (const variant of variants) {
    const ready = lookOf(`Ready ${variant}`);
    const waiting = lookOf(`Waiting ${variant}`);

    expect(backgroundOf(waiting.button)).not.toBe(backgroundOf(ready.button));
  }
  for (const variant of ["filled", "tonal", "danger"]) {
    expect(lookOf(`Waiting ${variant}`).lightness).toBeGreaterThan(lookOf(`Ready ${variant}`).lightness);
  }
  for (const variant of ["filled", "tonal", "outlined"]) {
    expect(labelContrastOf(lookOf(`Waiting ${variant}`).button)).toBeLessThan(
      labelContrastOf(lookOf(`Ready ${variant}`).button),
    );
  }
  expect(luminanceOf(lookOf("Waiting outlined").edge)).toBeGreaterThan(luminanceOf(lookOf("Ready outlined").edge));
});

test("a button with aria-disabled keeps focus", async () => {
  const screen = await render(<PrimaryButton type="submit">Create account</PrimaryButton>);
  const button = screen.getByRole("button", { name: "Create account" });

  await userEvent.tab();
  await expect.element(button).toHaveFocus();

  await screen.rerender(
    <PrimaryButton type="submit" aria-disabled="true">
      Create account
    </PrimaryButton>,
  );

  await expect.element(button).toHaveAttribute("aria-disabled", "true");
  await expect.element(button).not.toHaveAttribute("disabled");
  await expect.element(button).toHaveFocus();
  expect(document.activeElement).toBe(button.element());
});

test.for([
  { variant: "filled", size: "default", height: 40, aroundLabel: 40 },
  { variant: "tonal", size: "default", height: 40, aroundLabel: 40 },
  { variant: "danger", size: "default", height: 40, aroundLabel: 40 },
  { variant: "filled", size: "compact", height: 36, aroundLabel: 40 },
  { variant: "outlined", size: "compact", height: 36, aroundLabel: 18 },
] as const)(
  "a button is as high as its size and as wide as its label with the space around it: $variant, $size",
  async ({ variant, size, height, aroundLabel }) => {
    const screen = await render(
      <Button variant={variant} size={size}>
        Save
      </Button>,
    );
    const button = screen.getByRole("button", { name: "Save" }).element();
    const label = document.createRange();
    label.selectNodeContents(button);

    const box = button.getBoundingClientRect();

    expect(box.height).toBe(height);
    expect(box.width - label.getBoundingClientRect().width).toBeCloseTo(aroundLabel, 1);
  },
);

/**
 * Renders a button that can be used and two that cannot with the colors of a contrast theme of the system, and beside
 * them a text in the gray of that theme.
 *
 * @param variant - The variant of the three buttons.
 * @returns The finder of a button by its name, and the gray.
 */
const renderInContrastTheme = async (variant: ButtonVariant) => {
  await showContrastTheme();
  const screen = await render(
    <>
      <Button variant={variant}>At rest</Button>
      <Button variant={variant} disabled>
        Disabled
      </Button>
      <Button variant={variant} aria-disabled="true">
        Waiting
      </Button>
      <span style={{ color: "GrayText" }}>Gray</span>
    </>,
  );
  return {
    buttonOf: (name: string) => screen.getByRole("button", { name }),
    gray: getComputedStyle(screen.getByText("Gray").element()).color,
  };
};

if (server.browser === "chromium") {
  test.for(["filled", "tonal", "outlined", "danger"] as const)(
    "an unavailable button is gray with a contrast theme of the system: %s",
    async (variant) => {
      const { buttonOf, gray } = await renderInContrastTheme(variant);
      const colorsOf = (name: string) => {
        const { color, borderTopColor } = getComputedStyle(buttonOf(name).element());
        return [color, borderTopColor];
      };

      expect(colorsOf("At rest")).not.toContain(gray);
      for (const name of ["Disabled", "Waiting"]) {
        expect(colorsOf(name)).toEqual([gray, gray]);
        await userEvent.hover(buttonOf(name), { force: true });
        expect(colorsOf(name)).toEqual([gray, gray]);
      }
    },
  );

  test.for(["filled", "tonal", "outlined", "danger"] as const)(
    "a button keeps its shape with a contrast theme of the system: %s",
    async (variant) => {
      const { buttonOf } = await renderInContrastTheme(variant);

      for (const name of ["At rest", "Disabled", "Waiting"]) {
        const style = getComputedStyle(buttonOf(name).element());
        expect([style.borderTopWidth, style.borderTopStyle]).toEqual(["1px", "solid"]);
        expect(luminanceOf(style.borderTopColor)).not.toBeCloseTo(
          luminanceOf(getComputedStyle(document.body).backgroundColor),
          1,
        );
      }
    },
  );
}
