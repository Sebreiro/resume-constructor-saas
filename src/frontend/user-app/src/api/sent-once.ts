/**
 * What every call that changes something has in common. A call is sent once: a request that changes something is never
 * repeated by itself. A settled call is dropped from the mutation cache as soon as no screen reads it, so nothing of
 * its request, such as a password, a token, an address or a text of the user, stays in a cache.
 */
export const sentOnce = { retry: false, gcTime: 0 } as const;
