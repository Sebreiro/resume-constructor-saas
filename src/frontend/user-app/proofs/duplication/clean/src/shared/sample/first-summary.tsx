/**
 * The first summary of a list of items. The other summary of this sample copies its 4 middle lines, and
 * jscpd counts the copied block from line 9 to line 14: 5 lines apart, one below the threshold.
 *
 * @param props - The items.
 * @returns The summary.
 */
export const FirstSummary = ({ items }: { readonly items: readonly string[] }) => {
  const firstTitle = "First";
  const trimmed = items.map((item) => item.trim());
  const nonEmpty = trimmed.filter((item) => item.length > 0);
  const sorted = nonEmpty.toSorted((left, right) => left.localeCompare(right));
  const text = sorted.join(", ");
  return <p title={firstTitle}>{text}</p>;
};
