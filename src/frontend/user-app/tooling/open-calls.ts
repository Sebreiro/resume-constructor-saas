import ky from "ky";
import type { KyInstance } from "ky";

/**
 * The calls of the app that have not ended. A call ends after its last try: a failed read is sent again after a pause,
 * in which no request runs.
 */
const openCalls = new Set<Promise<unknown>>();

const remember = (call: Promise<unknown>): void => {
  const ended = call
    .catch(() => undefined)
    .finally(() => {
      openCalls.delete(ended);
    });
  openCalls.add(ended);
};

const { create } = ky;

/**
 * The app makes its one client when its module is loaded, so the setup of the component tests imports this file before
 * it imports the app.
 */
ky.create = (defaults) =>
  new Proxy<KyInstance>(create(defaults), {
    apply: (client, _self, [input, options]: Parameters<KyInstance>) => {
      const call = client(input, options);
      remember(call);
      return call;
    },
  });

/**
 * Waits until no call of the app runs, also none that it makes because of the end of another one.
 *
 * @returns A promise that settles then, and never rejects.
 */
export const callsEnded = async (): Promise<void> => {
  while (openCalls.size > 0) {
    await Promise.all(openCalls);
    await new Promise<void>((resolve) => {
      setTimeout(resolve);
    });
  }
};
