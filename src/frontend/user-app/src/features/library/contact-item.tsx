import { useId } from "react";
import { useDeleteContact } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { ContactText } from "./contact-form";
import type { ContactTextProps } from "./contact-form";
import { DeleteQuestion } from "./delete-question";
import styles from "./item-card.module.css";
import { ItemView } from "./item-view";
import type { ListedItemProps } from "./use-item-order";

/**
 * The props of {@link ContactItem}.
 */
export type ContactItemProps = ContactTextProps & ListedItemProps;

/**
 * The question before the delete of a contact.
 */
const ContactQuestion = ({ page, contact: { id, version } }: Pick<ContactItemProps, "page" | "contact">) => {
  const { t } = useTranslation("library");
  const deleteContact = useDeleteContact();

  return (
    <DeleteQuestion
      page={page}
      part={{ spot: "delete", kind: "contact", id }}
      version={version}
      remove={(shownVersion) => deleteContact({ contactId: id, params: { version: shownVersion } })}
      question={t("delete.contact")}
      confirm={t("delete.confirmContact")}
    />
  );
};

/**
 * One contact of the list: its text with its actions, or its form in their place.
 *
 * @param props - The page, the contact and its moves.
 * @returns The list item.
 */
export const ContactItem = ({ page, contact, moves }: ContactItemProps) => {
  const nameId = useId();
  const item = { kind: "contact", id: contact.id } as const;

  return (
    <li className={styles["item"]}>
      <ItemView
        page={page}
        item={item}
        nameId={nameId}
        moves={moves}
        canDelete
        text={
          <div id={nameId} className={styles["text"]}>
            <ContactText contact={contact} />
          </div>
        }
        question={<ContactQuestion page={page} contact={contact} />}
      />
    </li>
  );
};
