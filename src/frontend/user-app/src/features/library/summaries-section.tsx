import { useDeleteSummary, useOrderSummaries } from "@/api";
import type { SummaryResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { ItemSection } from "./item-section";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";
import { SummaryText } from "./summary-view";

/**
 * The summaries. The label of one names it for its buttons. One without a label is named by its place in the list,
 * which is not shown, so its move is announced by the new place alone.
 */
const summaryList: ListKind<SummaryResponseDto> = {
  kind: "summary",
  look: "hiddenName",
  textOf: ({ label, runs }) => <SummaryText label={label} runs={runs} />,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("summaries.add"),
      nameOf: ({ label }, number) => label ?? t("summaries.name", { number }),
      movedText: ({ label }, position, total) =>
        label == null
          ? t("announce.movedSummary", { position, total })
          : t("announce.moved", { name: isolatedName(label), position, total }),
      questionOf: ({ label }) =>
        label == null ? t("delete.summary") : t("delete.item", { name: isolatedName(label) }),
      confirmText: t("delete.confirmSummary"),
    };
  },
  useListCalls: () => {
    const [deleteSummary, orderSummaries] = [useDeleteSummary(), useOrderSummaries()];
    return {
      remove: (summaryId, params) => deleteSummary({ summaryId, params }),
      order: (data) => orderSummaries({ data }),
    };
  },
};

/**
 * What stands under the heading "Summaries": one card with every summary in the order of the user, and after it "Add a
 * summary", where the new one will be.
 *
 * @param props - The page.
 * @returns The list, and the button or the form.
 */
export const SummariesSection = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={summaryList} items={page.library.summaries} />
);
