import { expect, onTestFinished, test, vi } from "vitest";
import { render, renderHook } from "vitest-browser-react";
import { leaveForProvider, LeaveForProviderContext, useLeaveForProvider } from "@/api";
import type { LeaveForProvider } from "@/api";

/**
 * An address as the start call answers it: absolute, on an origin that is not the app's.
 */
const providerAddress = "https://accounts.provider.test/o/oauth2/v2/auth?state=5f2c8a1e";

const buttonLabel = "Continue with the provider";

const fragment = "#arrived";

/**
 * A screen reduced to the move: one button that leaves for the provider with the address. It reads the function
 * that moves from the api module's context, as every screen does.
 *
 * @returns The button.
 */
const LeaveButton = () => {
  const leave = useLeaveForProvider();

  return (
    <button
      type="button"
      onClick={() => {
        leave(providerAddress);
      }}
    >
      {buttonLabel}
    </button>
  );
};

test("the helper assigns the window's location", () => {
  const { pathname, search } = window.location;
  onTestFinished(() => {
    window.history.replaceState(window.history.state, "", `${pathname}${search}`);
  });

  expect(window.location.hash).toBe("");

  leaveForProvider(new URL(fragment, window.location.href).href);

  expect(window.location.hash).toBe(fragment);
  expect(window.location.pathname).toBe(pathname);
});

test.for([
  { name: "a script", address: "javascript:void (document.title = 'moved')" },
  { name: "a document of its own", address: "data:text/html,<p>moved</p>" },
  { name: "a page without encryption on another site", address: "http://accounts.provider.test/authorize" },
  { name: "an object of the app's own origin", address: `blob:${window.location.origin}/0f8fad5b` },
  { name: "a path", address: "/sign-up" },
  { name: "nothing", address: "" },
])("the helper refuses $name and the page stays", async ({ address }) => {
  const before = window.location.href;
  const title = document.title;

  expect(() => {
    leaveForProvider(address);
  }).toThrow();
  await new Promise((resolve) => {
    setTimeout(resolve, 50);
  });

  expect(window.location.href).toBe(before);
  expect(document.title).toBe(title);
});

test("with no stand-in a screen gets the helper itself", async () => {
  const { result } = await renderHook(() => useLeaveForProvider());

  expect(result.current).toBe(leaveForProvider);
});

test("a component test stands in for the helper: the stand-in gets the address and the page stays", async () => {
  const standIn = vi.fn<LeaveForProvider>();
  const address = window.location.href;
  const screen = await render(
    <LeaveForProviderContext value={standIn}>
      <LeaveButton />
    </LeaveForProviderContext>,
  );
  const button = screen.getByRole("button", { name: buttonLabel });

  await button.click();

  expect(standIn).toHaveBeenCalledExactlyOnceWith(providerAddress);
  expect(window.location.href).toBe(address);
  await expect.element(button).toBeVisible();
});
