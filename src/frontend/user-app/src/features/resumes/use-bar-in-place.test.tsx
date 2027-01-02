import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { useBarInPlace } from "./use-bar-in-place";

type Height = number | string;

const Bar = ({ height }: { readonly height: Height }) => {
  const barRef = useBarInPlace();

  return (
    <div ref={barRef} style={{ position: "sticky", top: 0, height, background: "white" }}>
      The bar
    </div>
  );
};

/**
 * A page with a control above the bar, 300 pixels, the bar when it has a height, and a control 1,000 pixels under it.
 */
const TestPage = ({ height }: { readonly height: Height | undefined }) => (
  <>
    <div style={{ height: 300 }}>
      <input aria-label="Above" />
    </div>
    <div>
      {height === undefined ? null : <Bar height={height} />}
      <div id="choices" style={{ height: 3000, paddingTop: 1000 }}>
        <input aria-label="Under" style={{ display: "block", margin: 0, height: 20 }} />
      </div>
    </div>
  </>
);

const openPage = async (height: Height) => {
  const { rerender, unmount } = await render(<TestPage height={height} />);
  return { giveHeight: (next: Height | undefined) => rerender(<TestPage height={next} />), unmount };
};

const under = page.getByLabelText("Under", { exact: true });

const topOfUnder = (): number => under.element().getBoundingClientRect().top;

const { style } = document.documentElement;

const settings = (): readonly string[] =>
  ["overflow-anchor", "scroll-padding-top", "--bar-height"].map((name) => style.getPropertyValue(name));

test("the root has the room of the bar while it is there, and its own settings again when it is gone", async () => {
  onTestFinished(() => {
    style.removeProperty("scroll-padding-top");
  });
  style.setProperty("scroll-padding-top", "7px");

  const { giveHeight } = await openPage(40);

  expect(settings()).toEqual(["none", "56px", "40px"]);
  await giveHeight(90);
  expect(settings()).toEqual(["none", "106px", "90px"]);
  await giveHeight(undefined);
  expect(settings()).toEqual(["", "7px", ""]);
});

test("the settings go back when the whole page leaves", async () => {
  const { unmount } = await openPage(40);
  expect(settings()).toEqual(["none", "56px", "40px"]);

  await unmount();

  expect(settings()).toEqual(["", "", ""]);
});

test("a bar that gets higher and lower again leaves what is under it in its place", async () => {
  const { giveHeight } = await openPage(40);
  window.scrollTo(0, 800);
  expect(topOfUnder()).toBe(540);

  await giveHeight(90);
  expect(topOfUnder()).toBe(540);
  expect(window.scrollY).toBe(850);

  await giveHeight(30);
  expect(topOfUnder()).toBe(540);
  expect(window.scrollY).toBe(790);
});

test.for([
  ["with focus stands free of the bar", 30, true, 106],
  ["with focus and enough space stays", 110, true, 110],
  ["without focus stays, also under the bar", 30, false, 30],
  ["with focus that is scrolled out of the window stays there", -100, true, -100],
] as const)("when the bar gets higher, a control %s", async ([, top, hasFocus, expected]) => {
  const { giveHeight } = await openPage(10);
  if (hasFocus) {
    under.element().focus({ preventScroll: true });
  }
  window.scrollTo(0, 1310 - top);
  expect(topOfUnder()).toBe(top);

  await giveHeight(90);

  expect(topOfUnder()).toBe(expected);
});

test("a control above the bar with focus moves nothing", async () => {
  const { giveHeight } = await openPage(10);
  page.getByLabelText("Above").element().focus({ preventScroll: true });
  expect(window.scrollY).toBe(0);

  await giveHeight(90);

  expect(window.scrollY).toBe(80);
});

test("a bar that gets higher in a wider window gives more room and does not scroll the page", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(400, 800);
  const { giveHeight } = await openPage("10vw");
  window.scrollTo(0, 800);

  await page.viewport(800, 800);

  await expect.poll(settings).toEqual(["none", "96px", "80px"]);
  expect(window.scrollY).toBe(800);
  await giveHeight(90);
  expect(window.scrollY).toBe(810);
});
