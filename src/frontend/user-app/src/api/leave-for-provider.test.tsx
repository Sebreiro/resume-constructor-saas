import { expect, onTestFinished, test, vi } from "vitest";
import { render } from "vitest-browser-react";
import { leaveForProvider } from "@/api";

/**
 * The stand-in for the helper's module. A real move to an address of another origin would unload the test page, so
 * a component test of a screen that leaves for the provider replaces the module as this file does and asserts on
 * the address the stand-in got.
 */
vi.mock(import("./leave-for-provider"), () => ({ leaveForProvider: vi.fn<(address: string) => void>() }));

/**
 * An address as the start call answers it: absolute, on an origin that is not the app's.
 */
const providerAddress = "https://accounts.provider.test/o/oauth2/v2/auth?state=5f2c8a1e";

const buttonLabel = "Continue with the provider";

const fragment = "#arrived";

/**
 * A screen reduced to the move: one button that leaves for the provider with the address, through the api module's
 * index as a screen does.
 *
 * @returns The button.
 */
const LeaveButton = () => (
  <button
    type="button"
    onClick={() => {
      leaveForProvider(providerAddress);
    }}
  >
    {buttonLabel}
  </button>
);

test("the helper assigns the window's location", async () => {
  const actual = await vi.importActual<{ leaveForProvider: (address: string) => void }>("./leave-for-provider");
  const { pathname, search } = window.location;
  onTestFinished(() => {
    window.history.replaceState(window.history.state, "", `${pathname}${search}`);
  });

  expect(window.location.hash).toBe("");

  actual.leaveForProvider(fragment);

  expect(window.location.hash).toBe(fragment);
  expect(window.location.pathname).toBe(pathname);
});

test("a component test stands in for the helper: the stand-in gets the address and the page stays", async () => {
  const origin = window.location.origin;
  const screen = await render(<LeaveButton />);
  const button = screen.getByRole("button", { name: buttonLabel });

  expect(vi.isMockFunction(leaveForProvider)).toBe(true);

  await button.click();

  expect(leaveForProvider).toHaveBeenCalledExactlyOnceWith(providerAddress);
  expect(window.location.origin).toBe(origin);
  await expect.element(button).toBeVisible();
});
