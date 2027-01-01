/**
 * The first part of the key of every query whose answer holds data of the signed-in user. A query of a user's data
 * puts it before its own name, so the app finds every such answer by this one prefix. A query without it holds
 * nothing of a user, or is the session answer itself.
 */
export const userDataKey = ["user-data"] as const;
