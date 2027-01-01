import { useOrderContacts } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { ContactForm, ContactItem } from "./contact-item";
import { useContactName } from "./contact-kinds";
import styles from "./item-card.module.css";
import { PageButton } from "./item-form";
import { useItemOrder } from "./use-item-order";
import type { LibraryPage } from "./use-item-save";
import type { OpenPart } from "./use-open-part";

/**
 * The props of {@link ContactsPart}.
 */
export interface ContactsPartProps {
  /** The library page. */
  readonly page: LibraryPage;
}

const addContact: OpenPart = { spot: "add", kind: "contact" };

/**
 * What stands under the heading "Contacts": one card with every contact in the order of the user, and after it "Add a
 * contact", where the new one will be. The form of a new contact takes the place of that button, in a card of its own.
 *
 * @param props - The page.
 * @returns The list, and the button or the form.
 */
export const ContactsPart = ({ page }: ContactsPartProps) => {
  const { t } = useTranslation("library");
  const { library, openPart } = page;
  const nameOf = useContactName();
  const orderContacts = useOrderContacts();
  const { items: contacts, movesOf } = useItemOrder({
    page,
    list: addContact,
    items: library.contacts,
    send: (ids) => orderContacts({ data: { ids: [...ids] } }),
    announcementOf: (contact, position, total) => t("announce.moved", { name: nameOf(contact), position, total }),
  });
  const isAdding = openPart.part?.spot === "add" && openPart.part.kind === addContact.kind;

  return (
    <>
      {contacts.length === 0 ? null : (
        <ul className={styles["card"]} role="list">
          {contacts.map((contact) => (
            <ContactItem key={contact.id} page={page} contact={contact} moves={movesOf(contact)} />
          ))}
        </ul>
      )}
      {isAdding ? (
        <div className={styles["card"]}>
          <ContactForm page={page} part={addContact} />
        </div>
      ) : (
        <div className={styles["add"]}>
          <PageButton
            page={page}
            place={addContact}
            variant="tonal"
            onPress={() => {
              openPart.open(addContact);
            }}
          >
            {t("contacts.add")}
          </PageButton>
        </div>
      )}
    </>
  );
};
