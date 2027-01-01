import { useQuery } from "@tanstack/react-query";
import { useId } from "react";
import type { ReactNode } from "react";
import { libraryQueryOptions, sessionQueryOptions } from "@/api";
import type { LibraryResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { PageTitle } from "@/shared/ui";
import styles from "./library-screen.module.css";

/**
 * The props of {@link LibraryPart}.
 */
interface LibraryPartProps {
  /** The level of the heading: 2 for a part of the page, 3 for a part inside another one. */
  readonly level: 2 | 3;

  /** The text of the heading, which names the part. */
  readonly heading: string;

  /** The text that stands under the heading while the part has nothing to show; nothing when the part has something. */
  readonly empty: string | undefined;

  /** What stands under the heading and the text. */
  readonly children?: ReactNode;
}

/**
 * The props of {@link LibraryParts}.
 */
interface LibraryPartsProps {
  /** The library of the signed-in user. */
  readonly library: LibraryResponseDto;
}

/**
 * One part of the library page: a section named by its heading, with the text of an empty part 16 px under it.
 *
 * @param props - The level and the text of the heading, the text of an empty part, and what the part holds.
 * @returns The section.
 */
const LibraryPart = ({ level, heading, empty, children }: LibraryPartProps) => {
  const headingId = useId();
  const Heading = level === 2 ? "h2" : "h3";

  return (
    <section className={styles["part"]} aria-labelledby={headingId}>
      <Heading id={headingId} className={styles["heading"]}>
        {heading}
      </Heading>
      {empty === undefined ? null : <p className={styles["empty"]}>{empty}</p>}
      {children}
    </section>
  );
};

/**
 * The parts of a library that was loaded: the profile with the contacts inside it, and the work experience. Each part
 * with nothing in it says so under its heading.
 *
 * @param props - The library.
 * @returns The two parts.
 */
const LibraryParts = ({ library }: LibraryPartsProps) => {
  const { t } = useTranslation("library");
  const hasProfile = library.profile !== undefined && library.profile !== null;

  return (
    <>
      <LibraryPart level={2} heading={t("profile.heading")} empty={hasProfile ? undefined : t("profile.empty")}>
        <LibraryPart
          level={3}
          heading={t("contacts.heading")}
          empty={library.contacts.length > 0 ? undefined : t("contacts.empty")}
        />
      </LibraryPart>
      <LibraryPart
        level={2}
        heading={t("work.heading")}
        empty={library.jobs.length > 0 ? undefined : t("work.empty")}
      />
    </>
  );
};

/**
 * The library page at `/library`: its title, one sentence that says how the page works, and under them the parts of
 * the library of the signed-in user. The library is asked only when the session answer says signed in, so a visitor
 * never triggers a request for one. The parts are on the page only when the library is there: an empty part always
 * means that the library is empty.
 *
 * @returns The section with the title, the sentence and the parts.
 */
export const LibraryScreen = () => {
  const { t } = useTranslation("library");
  const { data: session } = useQuery(sessionQueryOptions());
  const isSignedIn = session?.state === "SignedIn";
  const { data: library } = useQuery({ ...libraryQueryOptions(), enabled: isSignedIn });

  return (
    <section>
      <PageTitle>{t("page.title")}</PageTitle>
      <p className={styles["sentence"]}>{t("page.sentence")}</p>
      {isSignedIn && library !== undefined ? <LibraryParts key={library.libraryId} library={library} /> : null}
    </section>
  );
};
