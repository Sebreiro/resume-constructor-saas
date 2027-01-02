/**
 * Everything by which a function can learn what was not given to it: the time, chance, the browser and its stores.
 */
export const outsideWorld: readonly unknown[] = [
  Date,
  crypto,
  performance,
  window,
  document,
  navigator,
  location,
  localStorage,
  sessionStorage,
  fetch,
  console,
  globalThis,
  self,
  setTimeout,
  setInterval,
  queueMicrotask,
  requestAnimationFrame,
  Math.random(),
];
