/**
 * The second summary of a list of items. The other summary of this sample copies its 5 middle lines, and
 * jscpd counts the copied block from line 9 to line 15: 6 lines apart, the threshold.
 *
 * @param props - The items.
 * @returns The summary.
 */
export const SecondSummary = ({ items }: { readonly items: readonly string[] }) => {
  const secondTitle = "Second";
  const trimmed = items.map((item) => item.trim());
  const nonEmpty = trimmed.filter((item) => item.length > 0);
  const unique = [...new Set(nonEmpty)];
  const sorted = unique.toSorted((left, right) => left.localeCompare(right));
  const text = sorted.join(", ");
  return <p title={secondTitle}>{text}</p>;
};
