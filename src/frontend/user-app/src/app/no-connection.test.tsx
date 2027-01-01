import { QueryObserver, onlineManager } from "@tanstack/react-query";
import { afterEach, expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import {
  applyAccountMock,
  applyLibraryMock,
  libraryReads,
  mockFilledLibrary,
  releaseHeldLibraryRequests,
  sentAccountRequests,
  sentLibraryRequests,
} from "@/api";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { openAppAt } from "./app-harness";
import { queryClient } from "./query-client";

const offlineText = "The app cannot reach the server. Check your connection and try again.";

const savedNotShownText = "Your change is saved, but your library could not be loaded again. Try again.";

const main = page.getByRole("main");

const alert = main.getByRole("alert");

const button = (name: string) => main.getByRole("button", { name, exact: true });

const fullName = main.getByRole("textbox", { name: "Full name", exact: true });

const libraryTitle = main.getByRole("heading", { level: 1, name: "Your library", exact: true });

/**
 * Opens a page of the app as a signed-in user with a filled library and two ways to sign in.
 *
 * @param address - The address of the page.
 * @returns A promise that settles when the page is open.
 */
const openSignedIn = async (address: string): Promise<void> => {
  await applyAccountMock({ session: "signed-in", waysIn: "both" });
  await applyLibraryMock({ library: mockFilledLibrary });
  await openAppAt(address);
};

/**
 * Opens the form of the profile and types another name.
 *
 * @returns A promise that settles when the name is typed.
 */
const typeName = async (): Promise<void> => {
  await button("Edit Profile").click();
  await fullName.fill("Ada Lovelace");
};

/**
 * Lists every change the app sent: the calls of the library and the ones of the account.
 *
 * @returns The names of the calls.
 */
const sentChanges = () => [...sentLibraryRequests(), ...sentAccountRequests()].map(({ operation }) => operation);

afterEach(() => {
  onlineManager.setOnline(true);
});

test.for([
  {
    operation: "saveProfile",
    address: "/library",
    press: async () => {
      await typeName();
      await button("Save").click();
    },
  },
  {
    operation: "deleteContact",
    address: "/library",
    press: async () => {
      await button("Delete E-mail ada@example.test").click();
      await button("Delete the contact").click();
    },
  },
  {
    operation: "orderContacts",
    address: "/library",
    press: () => button("Move down E-mail ada@example.test").click(),
  },
  {
    operation: "googleUnlink",
    address: "/account",
    press: () => button("Disconnect Google").click(),
  },
] as const)(
  "without a connection $operation fails with the offline text, and is not sent when the connection is back",
  async ({ operation, address, press }) => {
    await openSignedIn(address);
    await expect.element(button(address === "/library" ? "Edit Profile" : "Disconnect Google")).toBeVisible();
    await applyLibraryMock({ calls: { saveProfile: "offline", deleteContact: "offline", orderContacts: "offline" } });
    await applyAccountMock({ calls: { googleUnlink: "offline" } });
    onlineManager.setOnline(false);

    await press();

    await expect.element(alert).toHaveTextContent(offlineText);
    expect(sentChanges()).toEqual([operation]);

    await applyLibraryMock({ calls: { saveProfile: "ok", deleteContact: "ok", orderContacts: "ok" } });
    await applyAccountMock({ calls: { googleUnlink: "ok" } });
    onlineManager.setOnline(true);
    await waitForArrival();

    await expect.element(alert).toHaveTextContent(offlineText);
    expect(sentChanges()).toEqual([operation]);
  },
);

test("without a connection the library fails with the offline text, and is not asked when it is back", async () => {
  await openSignedIn("/account");
  await expect.element(button("Disconnect Google")).toBeVisible();
  await applyLibraryMock({ library: "offline" });
  onlineManager.setOnline(false);

  await page.getByRole("banner").getByRole("link", { name: "Library", exact: true }).click();

  await expect.element(libraryTitle).toBeVisible();
  await expect.element(alert, { timeout: 8000 }).toHaveTextContent(offlineText);
  const reads = libraryReads();

  await applyLibraryMock({ library: mockFilledLibrary });
  onlineManager.setOnline(true);
  await waitForArrival();

  await expect.element(alert).toHaveTextContent(offlineText);
  expect(libraryReads()).toBe(reads);

  await button("Try again").click();

  await expect.element(button("Edit Profile")).toBeVisible();
});

test("a change that is stored while the connection ends says that the library could not be read", async () => {
  await openSignedIn("/library");
  await typeName();
  await applyLibraryMock({ calls: { saveProfile: "loading" } });
  await button("Save").click();
  await expect.poll(sentChanges).toEqual(["saveProfile"]);
  await applyLibraryMock({ library: "offline" });
  onlineManager.setOnline(false);

  releaseHeldLibraryRequests();

  await expect.element(alert, { timeout: 8000 }).toHaveTextContent(savedNotShownText);
  expect(main.getByText("Ada Pérez").elements()).toHaveLength(0);
});

test("a component test has the defaults of the app for every query and every call", async () => {
  const { queryClient: clientOfTests } = await renderScreen(<p>A page</p>, { path: "/" });

  expect(clientOfTests.getDefaultOptions()).toEqual(queryClient.getDefaultOptions());
  expect(queryClient.getDefaultOptions()).toMatchObject({
    queries: { retry: false, networkMode: "always" },
    mutations: { networkMode: "always" },
  });
});

test("a query that failed is asked again when the connection is back, when it does not say otherwise", async () => {
  const queryFn = vi.fn<() => Promise<string>>().mockRejectedValueOnce(new Error("no file")).mockResolvedValue("code");
  const options = { queryKey: ["the code of a part"], queryFn, staleTime: Infinity };
  queryClient.mount();
  const leave = new QueryObserver(queryClient, options).subscribe(() => undefined);
  onTestFinished(() => {
    leave();
    queryClient.unmount();
  });
  await expect.poll(() => queryClient.getQueryState(options.queryKey)?.status).toBe("error");

  onlineManager.setOnline(false);
  onlineManager.setOnline(true);

  await expect.poll(() => queryClient.getQueryData(options.queryKey)).toBe("code");
  expect(queryFn).toHaveBeenCalledTimes(2);
});
