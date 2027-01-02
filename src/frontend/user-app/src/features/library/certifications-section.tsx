import { useDeleteCertification, useOrderCertifications } from "@/api";
import type { CertificationResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { CertificationLines } from "@/shared/library-view";
import { ItemSection } from "./item-section";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";

const certificationList: ListKind<CertificationResponseDto> = {
  kind: "certification",
  look: "headed",
  textOf: ({ issuer, issued, expires, link }) => (
    <CertificationLines issuer={issuer} issued={issued} expires={expires} link={link} />
  ),
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("certifications.add"),
      confirmText: t("delete.confirmCertification"),
      nameOf: ({ name }) => name,
      questionOf: ({ name }) => t("delete.item", { name: isolatedName(name) }),
    };
  },
  useListCalls: () => {
    const [deleteCertification, orderCertifications] = [useDeleteCertification(), useOrderCertifications()];
    return {
      remove: (certificationId, params) => deleteCertification({ certificationId, params }),
      order: (data) => orderCertifications({ data }),
    };
  },
};

/**
 * What stands under the heading "Certifications": one card with every certification in the order of the user, its name
 * as a heading with what else is known of it, and after the card "Add a certification", where the new one will be.
 *
 * @param props - The page.
 * @returns The list, and the button or the form.
 */
export const CertificationsSection = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={certificationList} items={page.library.certifications} />
);
