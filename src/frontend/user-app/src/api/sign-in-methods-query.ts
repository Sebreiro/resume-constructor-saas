import { queryOptions } from "@tanstack/react-query";
import type { QueryClient } from "@tanstack/react-query";
import type { SignInMethodsResponseDto } from "./generated/model/sign-in-methods-response-dto.zod";

export type { SignInMethodsResponseDto } from "./generated/model/sign-in-methods-response-dto.zod";

/**
 * A stand-in that asks nothing yet.
 *
 * @returns Query options whose query never answers.
 */
export const signInMethodsQueryOptions = () =>
  queryOptions({
    queryKey: ["not built yet"],
    queryFn: (): Promise<SignInMethodsResponseDto> => Promise.reject(new Error("The ways-in query is not built yet.")),
    retry: false,
  });

/**
 * A stand-in that asks nothing yet.
 *
 * @param queryClient - The query client that holds the answer.
 * @returns A promise that settles at once.
 */
export const askSignInMethodsAgain = (queryClient: QueryClient): Promise<void> => {
  void queryClient;
  return Promise.resolve();
};
