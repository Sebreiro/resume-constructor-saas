import { useDeleteContact, useOrderContacts } from "@/api";
import type { ContactResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { ContactText } from "./contact-form";
import { useContactName } from "./contact-kinds";
import { ItemSection } from "./item-section";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";

const contactList: ListKind<ContactResponseDto> = {
  kind: "contact",
  look: "plain",
  textOf: (contact) => <ContactText contact={contact} />,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("contacts.add"),
      nameOf: useContactName(),
      questionOf: () => t("delete.contact"),
      confirmText: t("delete.confirmContact"),
    };
  },
  useListCalls: () => {
    const [deleteContact, orderContacts] = [useDeleteContact(), useOrderContacts()];
    return {
      remove: (contactId, version) => deleteContact({ contactId, params: { version } }),
      order: (ids) => orderContacts({ data: { ids: [...ids] } }),
    };
  },
};

/**
 * What stands under the heading "Contacts": one card with every contact in the order of the user, and after it "Add a
 * contact", where the new one will be.
 *
 * @param props - The page.
 * @returns The list, and the button or the form.
 */
export const ContactsPart = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={contactList} items={page.library.contacts} />
);
