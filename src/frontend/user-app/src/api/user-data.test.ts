import { QueryClient } from "@tanstack/react-query";
import { expect, test } from "vitest";
import * as api from "./index";
import { dropUserData, userDataKey } from "./user-data";

/**
 * The query options of the api module whose answer holds no data of a signed-in user: the session answer itself, which
 * the rule for the last user reads, the state of the service, and the sign-up of a visitor that is not finished.
 */
const withoutUserData = ["googlePendingSignUpQueryOptions", "serviceStatusQueryOptions", "sessionQueryOptions"];

const libraryKey = [...userDataKey, "library"];

const statusKey = ["status"];

test("every query of the api module has the prefix of the user's data, but the three that hold none", () => {
  const queries = Object.entries(api).filter(([name]) => name.endsWith("QueryOptions"));
  const withPrefix = queries.filter(([, options]) =>
    (options as () => { readonly queryKey: readonly unknown[] })().queryKey.includes(userDataKey[0]),
  );

  expect(withPrefix.map(([name]) => name).sort()).toEqual([
    "libraryQueryOptions",
    "resumeQueryOptions",
    "resumesQueryOptions",
    "signInMethodsQueryOptions",
  ]);
  expect(
    queries
      .filter((query) => !withPrefix.includes(query))
      .map(([name]) => name)
      .sort(),
  ).toEqual(withoutUserData);
});

test("drops every answer under the prefix and no other one", () => {
  const client = new QueryClient();
  client.setQueryData(libraryKey, "the library");
  client.setQueryData([...userDataKey, "sign-in-methods"], "the ways in");
  client.setQueryData(statusKey, "ready");

  dropUserData(client);

  expect(
    client
      .getQueryCache()
      .getAll()
      .map(({ queryKey }) => queryKey),
  ).toEqual([statusKey]);
});

test("cancels a running request, and its late answer is not stored", async () => {
  const client = new QueryClient();
  let answer: (library: string) => void = () => undefined;
  const queryFn = () =>
    new Promise<string>((resolve) => {
      answer = resolve;
    });
  const outcome = client.query({ queryKey: libraryKey, queryFn }).then(
    () => "answered",
    () => "cancelled",
  );

  dropUserData(client);
  answer("the library of the last user");

  await expect(outcome).resolves.toBe("cancelled");
  expect(client.getQueryCache().getAll()).toEqual([]);
});
