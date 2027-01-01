import { useRef } from "react";
import type { RefObject } from "react";
import { useSaveProfile } from "@/api";
import type { ProfileResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { ItemForm, PageButton } from "./item-form";
import { profileFields, profileFormValues, toProfileRequest } from "./item-values";
import type { ProfileFormValues } from "./item-values";
import { checkProfile } from "./library-field-checks";
import { useLibraryTexts } from "./library-texts";
import { ProfileFields } from "./profile-fields";
import styles from "./profile-part.module.css";
import { useItemSave } from "./use-item-save";
import type { LibraryPage } from "./use-item-save";
import type { OpenPart } from "./use-open-part";

/**
 * The props of {@link ProfilePart}.
 */
export interface ProfilePartProps {
  /** The library page. */
  readonly page: LibraryPage;
}

/**
 * The props of {@link ProfileForm}.
 */
interface ProfileFormProps extends ProfilePartProps {
  /** The form, by the name of the button that opened it. */
  readonly part: OpenPart;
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
const ProfileForm = ({ page, part }: ProfileFormProps) => {
  const { t } = useTranslation("library");
  const { fieldErrorText } = useLibraryTexts();
  const saveProfile = useSaveProfile();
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
    errorText: (field, error) => fieldErrorText(field, error),
    save: (values, version) =>
      saveProfile({
        data: {
          libraryId: page.library.libraryId,
          ...toProfileRequest(values),
          ...(version === undefined ? {} : { version }),
        },
      }),
    savedPlace: () => editProfile,
  });

  return (
    <ItemForm title={t(part.spot === "add" ? "profile.add" : "profile.edit")} form={form}>
      <ProfileFields inputs={inputs} {...fields} />
    </ItemForm>
  );
};

/**
 * The stored profile with "Edit".
 *
 * @param props - The page and the profile.
 * @returns The list and the button.
 */
const ProfileText = ({ page, profile }: ProfileTextProps) => {
  const { t } = useTranslation("library");

  return (
    <div className={styles["row"]}>
      <ProfileValues profile={profile} />
      <div className={styles["actions"]}>
        <PageButton
          page={page}
          place={editProfile}
          itemNameId={page.focus.idOf({ spot: "heading", kind: "profile" })}
          variant="outlined"
          size="compact"
          onPress={() => {
            page.openPart.open(editProfile);
          }}
        >
          {t("action.edit")}
        </PageButton>
      </div>
    </div>
  );
};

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
  const form = openPart.part?.kind === "profile" ? openPart.part : undefined;

  if (form === undefined && profile === undefined) {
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
      {form === undefined ? null : <ProfileForm page={page} part={form} />}
      {form !== undefined || profile === undefined ? null : <ProfileText page={page} profile={profile} />}
    </div>
  );
};
