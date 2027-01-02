import { memo, useRef } from "react";
import type { RefObject } from "react";
import { useSaveProfile } from "@/api";
import type { ProfileResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { ItemActions } from "./item-actions";
import styles from "./item-card.module.css";
import { useFieldErrorText } from "./field-texts";
import { FormPlace } from "./form-place";
import { ItemForm, PageButton } from "./item-form";
import { profileFields, profileFormValues, toProfileRequest } from "./item-values";
import type { ProfileFormValues } from "./item-values";
import { checkProfile } from "./library-field-checks";
import { profileTexts } from "./library-texts";
import { ProfileFields } from "./profile-fields";
import { useItemSave } from "./use-item-save";
import type { LibraryPage, OpenItemProps } from "./library-page";
import { pageAt } from "./page-at-rest";
import type { OpenPart } from "./use-open-part";
import { WaitingPart } from "./waiting-part";

/**
 * The props of {@link ProfilePart}.
 */
export interface ProfilePartProps {
  /** The library page. */
  readonly page: LibraryPage;
}

/**
 * The props of {@link ProfileValues}.
 */
interface ProfileValuesProps {
  /** The stored profile. */
  readonly profile: ProfileResponseDto;
}

/**
 * The props of {@link ProfileText}.
 */
type ProfileTextProps = ProfilePartProps & ProfileValuesProps;

const addProfile: OpenPart = { spot: "add", kind: "profile" };

const editProfile: OpenPart = { spot: "edit", kind: "profile" };

const isSameProfile = (values: ProfileFormValues, profile: ProfileResponseDto | undefined): boolean => {
  const { fullName, location } = profileFormValues(profile);
  return values.fullName === fullName && values.location === location;
};

/**
 * The stored name and location as a description list. A location that is not entered is left out with its label.
 *
 * @param props - The profile.
 * @returns The list.
 */
const ProfileValues = ({ profile: { fullName, location } }: ProfileValuesProps) => {
  const { t } = useTranslation("library");

  return (
    <dl className={styles["text"]}>
      <div>
        <dt className={styles["label"]}>{t("field.fullName")}</dt>
        <dd className={styles["value"]} dir="auto">
          {fullName}
        </dd>
      </div>
      {location ? (
        <div>
          <dt className={styles["label"]}>{t("field.location")}</dt>
          <dd className={styles["value"]} dir="auto">
            {location}
          </dd>
        </div>
      ) : null}
    </dl>
  );
};

/**
 * The form of the profile: the full name and the location.
 *
 * @param props - The page and the name of the form.
 * @returns The form.
 */
export const ProfileForm = ({ page, part }: OpenItemProps) => {
  const { t } = useTranslation("library");
  const errorText = useFieldErrorText(profileTexts);
  const saveProfile = useSaveProfile();
  const { libraryId } = page.library;
  const fullNameRef: RefObject<HTMLInputElement | null> = useRef(null);
  const locationRef: RefObject<HTMLInputElement | null> = useRef(null);
  const inputs = { fullName: fullNameRef, location: locationRef };
  const { form, ...fields } = useItemSave({
    page,
    part,
    fields: profileFields,
    inputs,
    find: ({ profile }) => profile ?? undefined,
    valuesOf: profileFormValues,
    isSame: isSameProfile,
    requestOf: toProfileRequest,
    savedText: (profile) => <ProfileValues profile={profile} />,
    check: checkProfile,
    errorText,
    savedPlace: () => editProfile,
    add: (values) => saveProfile({ data: { libraryId, ...toProfileRequest(values) } }),
    edit: (values, { version }) => saveProfile({ data: { libraryId, ...toProfileRequest(values), version } }),
  });

  return (
    <ItemForm title={t(part.spot === "add" ? "profile.add" : "profile.edit")} form={form}>
      <ProfileFields inputs={inputs} {...fields} />
    </ItemForm>
  );
};

/**
 * The stored profile with "Edit". It is drawn again only when it gets something else, as an item of a list is.
 *
 * @param props - The page as `pageAt` gives it for the profile, and the profile.
 * @returns The list and the button.
 */
const ProfileText = memo(({ page, profile }: ProfileTextProps) => (
  <div className={styles["row"]}>
    <ProfileValues profile={profile} />
    <ItemActions
      page={page}
      item={{ kind: "profile" }}
      nameId={page.focus.idOf({ spot: "heading", kind: "profile" })}
    />
  </div>
));

/**
 * What stands under the heading "Profile": the button "Add your profile" while there is none, else a card with the
 * profile. The form takes the place of the button or of the text, and it keeps its place and what was typed when the
 * library is read again under it.
 *
 * @param props - The page.
 * @returns The button, the text or the form.
 */
export const ProfilePart = ({ page }: ProfilePartProps) => {
  const { t } = useTranslation("library");
  const { library, openPart } = page;
  const profile = library.profile ?? undefined;
  const isFormOpen = page.formAt?.kind === "profile";

  if (!isFormOpen && profile === undefined) {
    return (
      <div className={styles["add"]}>
        <PageButton
          page={page}
          place={addProfile}
          variant="tonal"
          onPress={() => {
            openPart.open(addProfile);
          }}
        >
          {t("profile.add")}
        </PageButton>
      </div>
    );
  }

  return (
    <div className={styles["card"]}>
      {isFormOpen ? <FormPlace page={page} /> : null}
      {isFormOpen || profile === undefined ? null : (
        <WaitingPart page={page}>
          <ProfileText page={pageAt(page, editProfile)} profile={profile} />
        </WaitingPart>
      )}
    </div>
  );
};
