import type {} from "@vitest/browser-playwright";
import { onTestFinished } from "vitest";
import { cdp } from "vitest/browser";

/**
 * For component tests only. Shows the page with the colors of a contrast theme of the system, until the test ends. Only
 * Chromium can do it in a component test.
 */
export const showContrastTheme = async (): Promise<void> => {
  const show = (value: string): Promise<unknown> =>
    cdp().send("Emulation.setEmulatedMedia", { features: [{ name: "forced-colors", value }] });
  onTestFinished(async () => {
    await show("none");
  });
  await show("active");
};
