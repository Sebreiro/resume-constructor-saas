import { createContext, use } from "react";

/**
 * A function that moves the browser to the address of the sign-in provider.
 */
export type LeaveForProvider = (address: string) => void;

/**
 * Tells whether the browser may be sent to an address: an absolute one with encryption, as every real provider has,
 * or one of the app's own origin, as the local stand-in has in development and in the browser tests. So an address
 * that runs a script or opens a document of its own is never followed.
 *
 * @param address - The address to check.
 * @returns `true` for an address the browser may be sent to; an address that is not absolute throws.
 */
const isProviderAddress = (address: string): boolean => {
  const { protocol, origin } = new URL(address);
  return protocol === "https:" || (protocol === "http:" && origin === window.location.origin);
};

/**
 * Moves the browser to the address of the sign-in provider, which the start call of a sign-in answered. The page is
 * unloaded: nothing of the app runs after the move, and the provider sends the browser back to the backend when it
 * is done.
 *
 * It is the only place of the app that assigns the window's location. A screen does not call it by name: it reads
 * the function from {@link useLeaveForProvider}, so a component test can stand in for it. A screen passes only the
 * address the server answered, never an address of its own making. An address no provider can have makes the function
 * throw and moves nothing, so the screen shows the text of a failed request.
 *
 * @param address - The absolute address of the provider's page, as the server answered it.
 */
export const leaveForProvider: LeaveForProvider = (address) => {
  if (!isProviderAddress(address)) {
    throw new Error("The server answered an address that is no page of a sign-in provider.");
  }
  window.location.assign(address);
};

/**
 * Carries the function that leaves for the provider to the screens. Its default value is {@link leaveForProvider},
 * so the app needs no provider. A component test wraps a screen in this context with a stand-in as the value and
 * asserts on the address the stand-in got, because a real move would unload the test page.
 *
 * The stand-in comes through a context and not through a replaced module: the setup of the component tests loads
 * the api module before any test file, so a test cannot replace a module of it afterwards.
 */
export const LeaveForProviderContext = createContext<LeaveForProvider>(leaveForProvider);

/**
 * Gives a screen the function that leaves for the provider: {@link leaveForProvider} in the app, and the stand-in
 * of the nearest {@link LeaveForProviderContext} in a component test.
 *
 * @returns The function that moves the browser to the provider's address.
 */
export const useLeaveForProvider = (): LeaveForProvider => use(LeaveForProviderContext);
