import { queryOptions } from "@tanstack/react-query";
import type { GooglePendingSignUpResponseDto } from "./generated/model/google-pending-sign-up-response-dto.zod";

export type { GooglePendingSignUpResponseDto } from "./generated/model/google-pending-sign-up-response-dto.zod";

/**
 * The query options for the pending Google sign-up. Not built yet: it asks nothing.
 *
 * @returns Query options that send no request.
 */
export const googlePendingSignUpQueryOptions = () =>
  queryOptions({
    queryKey: ["not built"],
    queryFn: (): Promise<GooglePendingSignUpResponseDto> => Promise.resolve({ state: "None" }),
  });
